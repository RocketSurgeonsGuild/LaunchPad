using System.Text;
using System.Threading.Channels;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

namespace Events.Producers.ServerSentEvents.Tests;

/// <summary>
///     What an event host does about its clients: one that can't keep up is disconnected and holds up nobody, one that leaves is forgotten, and
///     one that hears nothing is kept alive.
/// </summary>
/// <remarks>The clients read through <see cref="Body" />, whose writes wait until the test says so, so nothing here depends on timing.</remarks>
public partial class ServerSentEventsClientsTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Disconnect_A_Client_That_Cannot_Keep_Up_And_Send_The_Others_Everything()
    {
        // Without the comments that keep a client connected, which would come between the events after 15 seconds.
        await using var app = await Application.Start(builder => builder.Services.Configure<ServerSentEventsOptions>(options => (options.ClientBufferCapacity, options.KeepAliveInterval) = (2, Timeout.InfiniteTimeSpan)));
        var clients = new TestClients(app.Services);
        using var slow = Connect(clients);
        using var fast = Connect(clients);
        await slow.Body.Next();
        await fast.Body.Next();
        slow.Body.Block();

        // One event is being written, two wait, and the fourth is one too many.
        for (var i = 1; i <= 4; i++)
        {
            await Push(clients, $"hold {i}");
            await ( await fast.Body.Next() ).Should().Contain($"hold {i}");
            if (i == 1) await slow.Body.Blocked.WaitAsync(Cancellation);
        }

        // The slow client's own writes never went on, so what ended it is the publisher, which waited for nobody.
        await slow.Task.WaitAsync(Cancellation);
        await slow.Aborted.Should().BeTrue();
        await fast.Task.IsCompleted.Should().BeFalse();
        await clients.Count.Should().BeEqualTo(1);

        await Push(clients, "hold 5");
        await ( await fast.Body.Next() ).Should().Contain("hold 5");
    }

    [Test]
    public async Task Should_Forget_A_Client_That_Leaves()
    {
        await using var app = await Application.Start();
        var clients = new TestClients(app.Services);
        using var client = Connect(clients);
        await ( await client.Body.Next() ).Should().BeEqualTo(": connected\n\n");
        await clients.Count.Should().BeEqualTo(1);

        await client.Leave();

        await client.Task.WaitAsync(Cancellation);
        await clients.Count.Should().BeEqualTo(0);
        await client.Aborted.Should().BeFalse();
    }

    [Test]
    public async Task Should_Keep_A_Quiet_Connection_Alive()
    {
        var time = new FakeTimeProvider();
        await using var app = await Application.Start(builder => builder.Services.AddSingleton<TimeProvider>(time));
        var clients = new TestClients(app.Services);
        using var client = Connect(clients);
        await ( await client.Body.Next() ).Should().BeEqualTo(": connected\n\n");
        // The timer starts right after the first bytes; an event that has come through says it has.
        await Push(clients, "weather");
        await ( await client.Body.Next() ).Should().Contain("weather");

        time.Advance(TimeSpan.FromSeconds(14));
        // One that came too early would be before the event.
        await Push(clients, "still too windy");
        await ( await client.Body.Next() ).Should().Contain("still too windy");
        time.Advance(TimeSpan.FromSeconds(1));
        await ( await client.Body.Next() ).Should().BeEqualTo(": keep-alive\n\n");
        time.Advance(TimeSpan.FromSeconds(15));
        await ( await client.Body.Next() ).Should().BeEqualTo(": keep-alive\n\n");
    }

    [Test]
    public async Task Should_Fail_To_Send_An_Event_No_Json_Context_Declares()
    {
        await using var app = await Application.Start();
        var pusher = new ServerSentEventsPusher<TestClients>(new(app.Services), Host<Undeclared>());

        // Whether or not a client is connected, so it is found before the first one is.
        await Assert.That(async () => await pusher.PushAsync(Publish(new Undeclared("x")), Cancellation)).Throws<NotSupportedException>();
    }

    [Test]
    public async Task Should_Check_The_Options()
    {
        var options = new ServerSentEventsOptions();

        await options.ClientBufferCapacity.Should().BeEqualTo(256);
        await options.KeepAliveInterval.Should().BeEqualTo(TimeSpan.FromSeconds(15));
        await Assert.That(() => options.ClientBufferCapacity = 0).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => options.KeepAliveInterval = TimeSpan.Zero).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => options.KeepAliveInterval = TimeSpan.MaxValue).Throws<ArgumentOutOfRangeException>();
        options.KeepAliveInterval = Timeout.InfiniteTimeSpan;
        await options.KeepAliveInterval.Should().BeEqualTo(Timeout.InfiniteTimeSpan);
    }

    // PeriodicTimer takes an infinite period, and never ticks.
    [Test]
    public async Task Should_Send_Events_Without_Keep_Alive()
    {
        await using var app = await Application.Start(
            builder => builder.Services.Configure<ServerSentEventsOptions>(options => options.KeepAliveInterval = Timeout.InfiniteTimeSpan)
        );
        using var client = await app.Connect("/live/countdown");

        await app.Push(new CountdownHeld("weather"));

        await ( await client.Next() )!.Value.EventType.Should().BeEqualTo("countdown.held");
    }

    private static Task Push(TestClients clients, string reason) =>
        new ServerSentEventsPusher<TestClients>(clients, Host<CountdownHeld>()).PushAsync(Publish(new CountdownHeld(reason)), Cancellation).AsTask();

    private static EventHostMetadata Host<TEvent>()
        where TEvent : IEvent => new("TestEvents", [new() { EventType = typeof(TEvent), Name = TEvent.EventName, DocumentName = "internal" }]);

    private static PublishedEvent<TEvent> Publish<TEvent>(TEvent @event)
        where TEvent : notnull => new() { Id = Guid.CreateVersion7().ToString(), Time = DateTimeOffset.UtcNow, Event = @event };

    private static TestClient Connect(TestClients clients) => new(clients);

    [Event]
    private sealed partial record Undeclared(string Value);

    private sealed class TestClients(IServiceProvider services) : ServerSentEventsClients(services);

    private sealed class TestClient : IHttpRequestLifetimeFeature, IDisposable
    {
        private readonly CancellationTokenSource _left = new();

        public TestClient(TestClients clients)
        {
            var context = new DefaultHttpContext { Response = { Body = Body } };
            context.Features.Set<IHttpRequestLifetimeFeature>(this);
            RequestAborted = _left.Token;
            Task = clients.ConnectAsync(context);
        }

        public Body Body { get; } = new();

        public Task Task { get; }

        public bool Aborted { get; private set; }

        public CancellationToken RequestAborted { get; set; }

        public void Abort() => Aborted = true;

        public Task Leave() => _left.CancelAsync();

        public void Dispose()
        {
            _left.Cancel();
            _left.Dispose();
            Body.Dispose();
        }
    }

    // A response body the test reads write by write, whose writes can be made to wait for a client that never reads.
    private sealed class Body : Stream
    {
        private readonly Channel<string> _writes = Channel.CreateUnbounded<string>();
        private readonly TaskCompletionSource _blockedWrite = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _block;

        public Task Blocked => _blockedWrite.Task;

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public void Block() => _block = true;

        public async Task<string> Next() => await _writes.Reader.ReadAsync(Cancellation);

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_block)
            {
                _blockedWrite.TrySetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            await _writes.Writer.WriteAsync(Encoding.UTF8.GetString(buffer.Span), cancellationToken);
        }

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
