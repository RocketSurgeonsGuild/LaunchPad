using System.Buffers;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using MessagePack;
using MessagePack.Formatters;
using MessagePack.Resolvers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

namespace Events.Producers.SignalR.Tests;

/// <summary>
///     The clients of an event host can speak MessagePack once the application adds SignalR's MessagePack protocol. They get what a JSON client
///     gets: the same names, and strings where JSON has them.
/// </summary>
public class MessagePackTests
{
    private static readonly RocketLaunched _launched = new(new("0198f3a0-0000-7000-8000-000000000001"), "39A", LaunchWindow.Backup);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // An application adds the protocol before its joints run, or after its event hosts.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Send_The_Same_Data_Over_Both_Protocols(bool first)
    {
        await using var app = await Application.Start(
            builder =>
            {
                if (!first) SignalREventHost.AddHub<TestHub>(builder.Services);
                builder.Services.AddSignalR().AddMessagePackProtocol();
            }
        );
        await using var json = await app.Connect("/events/launch", "director", "RocketLaunched");
        await using var messagePack = await Connect(app, "/events/launch", "director", "RocketLaunched");

        await app.Push(_launched);

        var received = await messagePack.Next();
        await received.Event.GetRawText().Should().BeEqualTo("""{"rocketId":"0198f3a0-0000-7000-8000-000000000001","pad":"39A","window":"backup"}""");
        var expected = await json.Next();
        await received.Event.GetRawText().Should().BeEqualTo(expected.Event.GetRawText());
        await received.Attributes.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(["id", "type", "time", "traceparent"]);
        await JsonElement.DeepEquals(received.Attributes, expected.Attributes).Should().BeTrue();
    }

    // What the docs say to declare in a .NET client: the names of the wire, and a date as the string it is.
    [Test]
    public async Task Should_Give_A_Client_Its_Own_Types()
    {
        await using var app = await Application.Start(AddMessagePack);
        await using var connection = app.Client("/events/launch", "director", configure: builder => builder.AddMessagePackProtocol());
        var called = new TaskCompletionSource<(LaunchedMessage Event, AttributesMessage Attributes)>();
        connection.On<LaunchedMessage, AttributesMessage>("RocketLaunched", (@event, attributes) => called.TrySetResult((@event, attributes)));
        await connection.Connect();

        await app.Push(_launched);

        var (launched, sent) = await called.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await launched.RocketId.Should().BeEqualTo(_launched.RocketId);
        await launched.Pad.Should().BeEqualTo("39A");
        await sent.Type.Should().BeEqualTo("RocketLaunched");
        await DateTimeOffset.TryParse(sent.Time, CultureInfo.InvariantCulture, out _).Should().BeTrue();
    }

    // Byte for byte what MessagePack's own library makes of the JSON, at the edges of every size it has.
    [Test]
    [Arguments("[0,1,127,128,255,256,65535,65536,4294967295,4294967296,9223372036854775807,9223372036854775808,18446744073709551615]")]
    [Arguments("[-1,-32,-33,-128,-129,-32768,-32769,-2147483648,-2147483649,-9223372036854775808]")]
    [Arguments("[true,false,null,{},[],\"\",\"é🚀\",{\"a\":{\"b\":[1,\"c\"]}}]")]
    public async Task Should_Write_MessagePack(string json) => await ( await Write(json) ).Should().BeEquivalentTo(MessagePackSerializer.ConvertFromJson(json, cancellationToken: Cancellation));

    [Test]
    [Arguments(15)]
    [Arguments(16)]
    [Arguments(31)]
    [Arguments(32)]
    [Arguments(255)]
    [Arguments(256)]
    [Arguments(65535)]
    [Arguments(65536)]
    public async Task Should_Write_Strings_Arrays_And_Maps_Of_Every_Size(int count)
    {
        var json = JsonSerializer.Serialize(
            new object[] { new string('x', count), Enumerable.Repeat(1, count).ToArray(), Enumerable.Range(0, count).ToDictionary(i => $"k{i}", i => i) }
        );

        await ( await Write(json) ).AsSpan().SequenceEqual(MessagePackSerializer.ConvertFromJson(json, cancellationToken: Cancellation)).Should().BeTrue();
    }

    // A number that isn't an integer is a 64-bit float, which holds fewer digits than JSON can.
    [Test]
    [Arguments("1.5", 1.5)]
    [Arguments("-0.1", -0.1)]
    [Arguments("1e300", 1e300)]
    [Arguments("18446744073709551616", 18446744073709551616d)]
    [Arguments("0.12345678901234567890123", 0.12345678901234568)]
    public async Task Should_Write_Other_Numbers_As_Floats(string json, double expected) =>
        await MessagePackSerializer.Deserialize<double>(await Write(json), cancellationToken: Cancellation).Should().BeEqualTo(expected);

    // The protocol is the whole application's, whose own hubs send what they always did.
    [Test]
    public async Task Should_Leave_The_Messages_Of_Other_Hubs_Alone()
    {
        await using var app = await Application.Start(AddMessagePack, app => app.MapHub<OwnHub>("/own"));
        await using var connection = app.Client("/own", configure: builder => builder.AddMessagePackProtocol());
        var called = new TaskCompletionSource<Undeclared>();
        connection.On<Undeclared>("own", value => called.TrySetResult(value));
        await connection.Connect();

        await app.Services.GetRequiredService<IHubContext<OwnHub>>().Clients.All.SendAsync("own", new Undeclared("x"), Cancellation);

        await ( await called.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation) ).Should().BeEqualTo(new Undeclared("x"));
        await ( await connection.InvokeAsync<string>("Echo", "hello", Cancellation) ).Should().BeEqualTo("hello");
    }

    // A serializer that can serialize nothing: the application's own is not asked to write an event.
    [Test]
    public async Task Should_Not_Use_The_MessagePack_Serializer()
    {
        await using var app = await Application.Start(
            builder => builder.Services.AddSignalR().AddMessagePackProtocol(options => options.SerializerOptions = options.SerializerOptions.WithResolver(CompositeResolver.Create(Array.Empty<IFormatterResolver>())))
        );
        await using var client = await Connect(app, "/live/countdown", null, "countdown.held");

        await app.Push(new CountdownHeld("weather"));

        await ( await client.Next() ).Event.GetRawText().Should().BeEqualTo("""{"reason":"weather"}""");
    }

    [Test]
    public async Task Should_Not_Let_A_MessagePack_Client_Call_The_Server()
    {
        await using var app = await Application.Start(AddMessagePack);
        await using var client = await Connect(app, "/live/countdown", null, "countdown.held");

        await Assert.That(async () => await client.Connection.InvokeAsync("OnConnectedAsync", Cancellation)).Throws<HubException>();
    }

    [Test]
    public async Task Should_Refuse_A_MessagePack_Client_Without_The_Protocol()
    {
        await using var app = await Application.Start();
        await using var connection = app.Client("/live/countdown", configure: builder => builder.AddMessagePackProtocol());

        var refused = await Assert.That(async () => await connection.StartAsync(Cancellation)).Throws<HubException>();

        await refused!.Message.Should().Contain("'messagepack' is not supported");
    }

    // A backplane writes a message in every protocol of the hub, and finds them here.
    [Test]
    public async Task Should_Give_A_Backplane_Both_Protocols()
    {
        await using var app = await Application.Start(AddMessagePack);

        var resolver = app.Services.GetRequiredService<IHubProtocolResolver>();

        await resolver.AllProtocols.Select(p => p.Name).Should().BeEquivalentTo(["json", "messagepack"]);
        await resolver.AllProtocols.Single(p => p.Name == "messagepack").Should().BeSameReferenceAs(resolver.GetProtocol("MessagePack", null));
    }

    private static void AddMessagePack(WebApplicationBuilder builder) => builder.Services.AddSignalR().AddMessagePackProtocol();

    private static async Task<Listener> Connect(WebApplication app, string route, string? role, params string[] events)
    {
        var listener = new Listener(app.Client(route, role, configure: builder => builder.AddMessagePackProtocol(options => options.SerializerOptions = RawResolver.Options)), events);
        await listener.Connection.Connect();
        return listener;
    }

    // Sends the JSON as an event and gives the bytes a client gets for it.
    private static async Task<byte[]> Write(string json)
    {
        await using var app = await Application.Start(
            builder =>
            {
                AddMessagePack(builder);
                SignalREventHost.AddHub<TestHub>(builder.Services);
                builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Add(AnyJsonContext.Default));
            },
            app => app.MapHub<TestHub>("/test")
        );
        await using var connection = app.Client(
            "/test",
            configure: builder => builder.AddMessagePackProtocol(options => options.SerializerOptions = RawResolver.Options)
        );
        var called = new TaskCompletionSource<byte[]>();
        connection.On<RawBytes, JsonElement>("raw", (raw, _) => called.TrySetResult(raw.Bytes));
        await connection.Connect();
        using var document = JsonDocument.Parse(json);
        await SignalRPusherTests.Pusher<TestHub, AnyJson>(app).PushAsync(new PublishedEvent<AnyJson> { Id = "1", Time = default, Event = new(document.RootElement) }, Cancellation);
        return await called.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
    }

    private sealed class TestHub : Hub;

    [SuppressMessage("Performance", "CA1812", Justification = "The service provider makes it.")]
    private sealed class OwnHub : Hub
    {
        [SuppressMessage("Performance", "CA1822", Justification = "SignalR calls it.")]
        public string Echo(string value) => value;
    }

    private sealed record RawBytes(byte[] Bytes);

    /// <summary>Reads any MessagePack as the bytes it is, or as JSON.</summary>
    private sealed class RawResolver : IFormatterResolver, IMessagePackFormatter<RawBytes>, IMessagePackFormatter<JsonElement>
    {
        private static readonly RawResolver _instance = new();

        public static MessagePackSerializerOptions Options { get; } = MessagePackSerializerOptions.Standard.WithResolver(_instance);

        public IMessagePackFormatter<T>? GetFormatter<T>() => this as IMessagePackFormatter<T> ?? BuiltinResolver.Instance.GetFormatter<T>();

        RawBytes IMessagePackFormatter<RawBytes>.Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options) => new(reader.ReadRaw().ToArray());

        JsonElement IMessagePackFormatter<JsonElement>.Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            using var document = JsonDocument.Parse(MessagePackSerializer.ConvertToJson(reader.ReadRaw(), options));
            return document.RootElement.Clone();
        }

        public void Serialize(ref MessagePackWriter writer, RawBytes value, MessagePackSerializerOptions options) => throw new NotSupportedException();
        public void Serialize(ref MessagePackWriter writer, JsonElement value, MessagePackSerializerOptions options) => throw new NotSupportedException();
    }
}

/// <summary>An event as a .NET client that speaks MessagePack declares it.</summary>
[MessagePackObject]
public sealed class LaunchedMessage
{
    [Key("rocketId")]
    public Guid RocketId { get; set; }

    [Key("pad")]
    public string? Pad { get; set; }
}

/// <summary>The second argument, declared the same way.</summary>
[MessagePackObject]
public sealed class AttributesMessage
{
    [Key("id")]
    public string? Id { get; set; }

    [Key("type")]
    public string? Type { get; set; }

    [Key("time")]
    public string? Time { get; set; }

    [Key("traceparent")]
    public string? TraceParent { get; set; }
}

/// <summary>An event that is whatever JSON a test has.</summary>
[Event(Name = "raw")]
[JsonConverter(typeof(AnyJsonConverter))]
public sealed partial record AnyJson(JsonElement Json);

internal sealed class AnyJsonConverter : JsonConverter<AnyJson>
{
    public override AnyJson Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(JsonElement.ParseValue(ref reader));

    public override void Write(Utf8JsonWriter writer, AnyJson value, JsonSerializerOptions options) => value.Json.WriteTo(writer);
}

[JsonSerializable(typeof(AnyJson))]
internal sealed partial class AnyJsonContext : JsonSerializerContext;
