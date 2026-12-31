using System.Buffers;
using System.Diagnostics;
using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.SignalR.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.SignalR;
using Rocket.Surgery.LaunchPad.Tests;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Events.Producers.SignalR.Tests;

/// <summary>
///     What an event host over SignalR writes and waits for: the event's JSON as the application's HTTP JSON options have it, no reflection, and
///     no client. Only a backplane is waited for, and its failure is the publish's.
/// </summary>
public class SignalRPusherTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // As server-sent events are written, so one schema describes the event. The attributes keep their CloudEvents names.
    [Test]
    public async Task Should_Write_An_Event_With_The_Http_Json_Options()
    {
        await using var app = await Application.Start(
            builder => builder.Services.PostConfigure<HttpJsonOptions>(options => options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseUpper)
        );
        await using var client = await app.Connect("/events/launch", "director", "RocketLaunched");

        await app.Publish(new RocketLaunched(default, "39A", LaunchWindow.Primary));

        var received = await client.Next();
        await received.Event.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(["ROCKET_ID", "PAD", "WINDOW"]);
        await received.Attributes.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(["id", "type", "time", "traceparent"]);
    }

    // Left to itself, SignalR would write the type it finds, here with a member the host's event does not have.
    [Test]
    public async Task Should_Write_An_Event_As_The_Type_Its_Host_Lists()
    {
        await using var app = await Application.Start(
            builder =>
            {
                AddTestHub(builder);
                builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Add(OwnJsonContext.Default));
            },
            app => app.MapHub<TestHub>("/test")
        );
        await using var client = await app.Connect("/test", null, "held");

        await Pusher<CountdownHeld>(app, "held").PushAsync(Publish<CountdownHeld>(new HeldWithSecret("weather", "secret")), Cancellation);

        await ( await client.Next() ).Event.GetRawText().Should().BeEqualTo("""{"reason":"weather"}""");
    }

    [Test]
    public async Task Should_Leave_Out_A_Trace_There_Is_Not()
    {
        await using var app = await Application.Start(AddTestHub, app => app.MapHub<TestHub>("/test"));
        await using var client = await app.Connect("/test", null, "held");

        await Pusher<CountdownHeld>(app, "held").PushAsync(Publish(new CountdownHeld("weather")), Cancellation);

        await ( await client.Next() ).Attributes.GetRawText().Should().BeEqualTo("""{"id":"1","type":"held","time":"2026-12-28T09:30:00+00:00"}""");
    }

    // SignalR's own options, which an application's other hubs write with, have its contexts and nothing that reflects.
    [Test]
    public async Task Should_Give_SignalR_The_Applications_Contexts_And_No_Reflection()
    {
        await using var app = await Application.Start();

        var json = app.Services.GetRequiredService<IOptions<JsonHubProtocolOptions>>().Value.PayloadSerializerOptions;

        await JsonSerializer.Serialize(new RocketLaunched(default, "39A", LaunchWindow.Backup), json.GetTypeInfo<RocketLaunched>()).Should().Contain("\"window\":\"backup\"");
        await Assert.That(() => json.GetTypeInfo<Undeclared>()).Throws<NotSupportedException>();
    }

    [Test]
    public async Task Should_Keep_The_SignalR_Json_Options_Of_The_Application()
    {
        // Options in use can't be changed any more.
        var own = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.KebabCaseLower, TypeInfoResolver = OwnJsonContext.Default };
        own.MakeReadOnly();
        await using var app = await Application.Start(
            builder =>
            {
                AddTestHub(builder);
                builder.Services.AddSignalR().AddJsonProtocol(options => options.PayloadSerializerOptions = own);
            },
            app => app.MapHub<TestHub>("/test")
        );
        await using var client = await app.Connect("/test", null, "own", "held");
        var hub = app.Services.GetRequiredService<IHubContext<TestHub>>();

        await hub.Clients.All.SendAsync("own", new Undeclared("x"), new Undeclared("y"), Cancellation);
        await Pusher<CountdownHeld>(app, "held").PushAsync(Publish(new CountdownHeld("weather")), Cancellation);

        await ( await client.Next() ).Event.GetRawText().Should().BeEqualTo("""{"some-value":"x"}""");
        await ( await client.Next() ).Event.GetRawText().Should().BeEqualTo("""{"reason":"weather"}""");
    }

    [Test]
    public async Task Should_Fail_To_Send_An_Event_No_Json_Context_Declares()
    {
        await using var app = await Application.Start(AddTestHub);

        // Whether or not a client is connected, so it is found before the first one is.
        await Assert.That(async () => await Pusher<Undeclared>(app, "Undeclared").PushAsync(Publish(new Undeclared("x")), Cancellation)).Throws<NotSupportedException>();
    }

    // A client whose connection takes nothing more holds up neither the publisher nor another client.
    [Test]
    public async Task Should_Not_Wait_For_A_Client_That_Does_Not_Read()
    {
        await using var app = await Application.Start(AddTestHub, app => app.MapHub<TestHub>("/test"));
        await using var fast = await app.Connect("/test", null, "held");
        await using var slow = await SlowClient.Connect(app.Services);
        var pusher = Pusher<CountdownHeld>(app, "held");

        for (var i = 0; i < 20; i++)
        {
            await pusher.PushAsync(Publish(new CountdownHeld(new('x', 1000))), Cancellation).AsTask().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
            await ( await fast.Next() ).Method.Should().BeEqualTo("held");
        }

        // What is written to it waits for what was written before, and nobody waits for that, so it may be full only now.
        await Wait.Until(() => slow.IsFull, Cancellation);
        await pusher.PushAsync(Publish(new CountdownHeld("weather")), Cancellation).AsTask().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await ( await fast.Next() ).Event.GetProperty("reason").GetString().Should().BeEqualTo("weather");
    }

    // What a backplane does is waited for: it can fail to take the event, and then the publish fails.
    [Test]
    public async Task Should_Fail_When_The_Backplane_Does()
    {
        await using var app = await Application.Start(
            builder =>
            {
                builder.Services.AddSingleton(typeof(HubLifetimeManager<>), typeof(BrokenBackplane<>));
                AddTestHub(builder);
            }
        );

        await Assert.That(async () => await app.Publish(new Rockets.Retired(default))).Throws<TimeoutException>();
    }

    // Nobody waits for it then: the log says so, and the span of the host in the trace of the publish.
    [Test]
    public async Task Should_Mark_The_Span_Of_The_Host_When_The_Backplane_Fails_After_A_Commit()
    {
        using var request = new Activity("request") { ActivityTraceFlags = ActivityTraceFlags.Recorded }.SetIdFormat(ActivityIdFormat.W3C).Start();
        using var spans = new Spans();
        var transaction = new OpenTransaction();
        await using var app = await Application.Start(
            builder =>
            {
                builder.Services.AddSingleton(typeof(HubLifetimeManager<>), typeof(BrokenBackplane<>));
                builder.Services.AddSingleton<IEventTransaction>(transaction);
                AddTestHub(builder);
            }
        );

        await app.Publish(new Rockets.Retired(default));
        var committed = DateTime.UtcNow;
        transaction.Commit!.Committed();

        await Wait.Until(() => Pushes().Any(), Cancellation);
        var push = Pushes().Single();
        await push.StartTimeUtc.Should().BeGreaterThanOrEqualTo(committed);
        await push.Status.Should().BeEqualTo(ActivityStatusCode.Error);
        await push.GetTagItem("error.type").Should().BeEqualTo("System.TimeoutException");

        IEnumerable<Activity> Pushes() => spans.Of(request.TraceId).Where(span => span.Kind == ActivityKind.Client);
    }

    [Test]
    public async Task Should_Not_Send_An_Event_Whose_Publish_Is_Cancelled()
    {
        await using var app = await Application.Start(AddTestHub);

        await Assert.That(async () => await Pusher<CountdownHeld>(app, "held").PushAsync(Publish(new CountdownHeld("weather")), new(true))).Throws<OperationCanceledException>();
    }

    // An event can be written as JSON and as MessagePack, whatever other protocols the application adds for its own hubs.
    [Test]
    public async Task Should_Refuse_A_Client_That_Speaks_Another_Protocol()
    {
        await using var app = await Application.Start(builder => builder.Services.AddSingleton<IHubProtocol, OtherProtocol>());
        await using var connection = app.Client("/live/countdown", configure: builder => builder.Services.AddSingleton<IHubProtocol, OtherProtocol>());

        var refused = await Assert.That(async () => await connection.StartAsync(Cancellation)).Throws<HubException>();

        await refused!.Message.Should().Contain("'other' is not supported");
    }

    private static void AddTestHub(WebApplicationBuilder builder) => SignalREventHost.AddHub<TestHub>(builder.Services);

    private static SignalRPusher<TestHub, TEvent> Pusher<TEvent>(WebApplication app, string name)
        where TEvent : notnull => new(app.Services, name);

    private static PublishedEvent<TEvent> Publish<TEvent>(TEvent @event)
        where TEvent : notnull => new() { Id = "1", Time = new(2026, 12, 28, 9, 30, 0, TimeSpan.Zero), Event = @event };

    private sealed class TestHub : Hub;

    /// <summary>A client that has connected and then reads nothing more, over a connection that holds a few kilobytes.</summary>
    private sealed class SlowClient(DefaultConnectionContext connection, Pipe toClient, Pipe toServer, Task running) : IAsyncDisposable
    {
        private const int Capacity = 4096;

        /// <summary>Whether the connection holds as much as it takes.</summary>
        public bool IsFull
        {
            get
            {
                if (!toClient.Reader.TryRead(out var read)) return false;
                var isFull = read.Buffer.Length >= Capacity;
                // Nothing is taken from it.
                toClient.Reader.AdvanceTo(read.Buffer.Start);
                return isFull;
            }
        }

        public static async Task<SlowClient> Connect(IServiceProvider services)
        {
            var toClient = new Pipe(new PipeOptions(pauseWriterThreshold: Capacity, resumeWriterThreshold: Capacity / 2, useSynchronizationContext: false));
            var toServer = new Pipe();
            var connection = new DefaultConnectionContext("slow", new Duplex(toServer.Reader, toClient.Writer), new Duplex(toClient.Reader, toServer.Writer));
            var running = services.GetRequiredService<HubConnectionHandler<TestHub>>().OnConnectedAsync(connection);
            await toServer.Writer.WriteAsync(Encoding.UTF8.GetBytes("""{"protocol":"json","version":1}""" + '\u001e'), Cancellation);
            await ( await Read(toClient.Reader) ).Should().BeEqualTo("{}\u001e");
            // The client is one of the hub's only after the handshake is answered, and before a call is.
            await toServer.Writer.WriteAsync(Encoding.UTF8.GetBytes("""{"type":1,"invocationId":"1","target":"None","arguments":[]}""" + '\u001e'), Cancellation);
            await ( await Read(toClient.Reader) ).Should().Contain("\"invocationId\":\"1\"");
            return new(connection, toClient, toServer, running);
        }

        private static async Task<string> Read(PipeReader reader)
        {
            var read = await reader.ReadAsync(Cancellation);
            var text = Encoding.UTF8.GetString(read.Buffer.ToArray());
            reader.AdvanceTo(read.Buffer.End);
            return text;
        }

        public async ValueTask DisposeAsync()
        {
            await toServer.Writer.CompleteAsync();
            await toClient.Reader.CompleteAsync();
            await running;
            await connection.DisposeAsync();
        }

        private sealed record Duplex(PipeReader Input, PipeWriter Output) : IDuplexPipe;
    }

    private sealed class OpenTransaction : IEventTransaction
    {
        public EventCommit? Commit { get; private set; }

        public bool TryJoin(EventCommit commit)
        {
            Commit = commit;
            return true;
        }
    }

    [SuppressMessage("Performance", "CA1812", Justification = "The service provider makes it.")]
    private sealed class BrokenBackplane<THub> : HubLifetimeManager<THub>
        where THub : Hub
    {
        public override async Task SendAllAsync(string methodName, object?[] args, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            throw new TimeoutException("the backplane");
        }

        public override Task OnConnectedAsync(HubConnectionContext connection) => throw new NotSupportedException();
        public override Task OnDisconnectedAsync(HubConnectionContext connection) => throw new NotSupportedException();
        public override Task SendAllExceptAsync(string methodName, object?[] args, IReadOnlyList<string> excludedConnectionIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendConnectionAsync(string connectionId, string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendConnectionsAsync(IReadOnlyList<string> connectionIds, string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendGroupAsync(string groupName, string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendGroupsAsync(IReadOnlyList<string> groupNames, string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendGroupExceptAsync(string groupName, string methodName, object?[] args, IReadOnlyList<string> excludedConnectionIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendUserAsync(string userId, string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task SendUsersAsync(IReadOnlyList<string> userIds, string methodName, object?[] args, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    /// <summary>JSON under another name, as far as anyone gets with it.</summary>
    [SuppressMessage("Performance", "CA1812", Justification = "The service provider makes it.")]
    private sealed class OtherProtocol : IHubProtocol
    {
        private readonly JsonHubProtocol _json = new();

        public string Name => "other";
        public int Version => 1;
        public TransferFormat TransferFormat => TransferFormat.Text;
        public bool IsVersionSupported(int version) => true;
        public bool TryParseMessage(ref ReadOnlySequence<byte> input, IInvocationBinder binder, [NotNullWhen(true)] out HubMessage? message) => _json.TryParseMessage(ref input, binder, out message);
        public void WriteMessage(HubMessage message, IBufferWriter<byte> output) => _json.WriteMessage(message, output);
        public ReadOnlyMemory<byte> GetMessageBytes(HubMessage message) => _json.GetMessageBytes(message);
    }
}

/// <summary>A type no JSON context the application's HTTP JSON options have declares.</summary>
public sealed record Undeclared(string SomeValue);

/// <summary>An event with more to it than the type a host lists.</summary>
public sealed record HeldWithSecret(string Reason, string Secret) : CountdownHeld(Reason);

/// <summary>A context an application gives only where a test says so.</summary>
[JsonSerializable(typeof(Undeclared))]
[JsonSerializable(typeof(HeldWithSecret))]
internal sealed partial class OwnJsonContext : JsonSerializerContext;
