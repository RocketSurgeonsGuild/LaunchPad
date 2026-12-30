using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Consumers.Tests;

/// <summary>What hands a delivery of any broker to the event's handler, and what an application can't start with.</summary>
public class EventReceiverTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Hand_The_Handler_The_Event_And_What_The_Message_Says_Of_It()
    {
        await using var services = Services();
        var deliveries = services.GetRequiredService<Deliveries>();
        var time = new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);

        var outcome = await Receiver(services).ReceiveAsync(Incoming("""{"pad":"39A"}""") with { Source = "control", Time = time, DeliveryCount = 3 }, Cancellation);

        await ( outcome.Value is Done ).Should().BeTrue();
        await deliveries.Handled.Single().Message.Should().BeEqualTo(new OnLaunched.Message(new("39A")) { Id = "1", Source = "control", Subscription = "crew", Time = time, DeliveryCount = 3 });
        await deliveries.Handled.Single().Token.Should().BeEqualTo(Cancellation);
    }

    [Test]
    public async Task Should_Answer_What_The_Handler_Does()
    {
        await using var services = Services();
        services.GetRequiredService<Deliveries>().Answer = message => message.Event.Pad == "39A" ? new Retry(TimeSpan.FromMinutes(1)) : new Reject("Unknown pad");

        await ( await Receiver(services).ReceiveAsync(Incoming("""{"pad":"39A"}"""), Cancellation) ).Value.Should().BeEqualTo(new Retry(TimeSpan.FromMinutes(1)));
        await ( await Receiver(services).ReceiveAsync(Incoming("""{"pad":"40"}"""), Cancellation) ).Value.Should().BeEqualTo(new Reject("Unknown pad"));
    }

    // Two deliveries share nothing, and nothing of one outlives it.
    [Test]
    public async Task Should_Open_A_Scope_For_Each_Delivery()
    {
        await using var services = Services();
        var receiver = Receiver(services);

        await receiver.ReceiveAsync(Incoming("""{"pad":"39A"}"""), Cancellation);
        await receiver.ReceiveAsync(Incoming("""{"pad":"40"}"""), Cancellation);

        var scopes = services.GetRequiredService<Deliveries>().Handled.Select(handled => handled.Scope).ToArray();
        await scopes.Distinct().Count().Should().BeEqualTo(2);
        await scopes.All(scope => scope.IsDisposed).Should().BeTrue();
    }

    // The transport decides about an exception, as it knows how often it has delivered the message.
    [Test]
    public async Task Should_Leave_An_Exception_Of_The_Handler_To_The_Transport()
    {
        await using var services = Services();
        services.GetRequiredService<Deliveries>().Answer = _ => throw new TimeoutException("the pad doesn't answer");

        await Assert.That(async () => await Receiver(services).ReceiveAsync(Incoming("""{"pad":"39A"}"""), Cancellation)).Throws<TimeoutException>();
        await services.GetRequiredService<Deliveries>().Handled.Single().Scope.IsDisposed.Should().BeTrue();
    }

    // Each would be the same the next time, so none is delivered again.
    [Test]
    [Arguments("Launched", """{"pad":""", RejectReasons.Unreadable)]
    [Arguments("Launched", "null", RejectReasons.Unreadable)]
    [Arguments("Launched", """{"pad":""}""", RejectReasons.Invalid)]
    [Arguments("Scrubbed", """{"reason":"weather"}""", RejectReasons.UnknownEvent)]
    [Arguments(null, """{"pad":"39A"}""", RejectReasons.UnknownEvent)]
    public async Task Should_Reject_What_Can_Never_Be_Handled(string? name, string body, string reason)
    {
        await using var services = Services();

        var outcome = await Receiver(services).ReceiveAsync(Incoming(body) with { Name = name }, Cancellation);

        await ( outcome.Value as Reject )!.Reason.Should().BeEqualTo(reason);
        await ( outcome.Value as Reject )!.Description!.Should().NotBeEmpty();
        await services.GetRequiredService<Deliveries>().Handled.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Not_Need_Rules_For_An_Event()
    {
        await using var services = Services();
        var receiver = EventReceiver.Create<Scrubbed, OnScrubbed.Message>(services, nameof(Scrubbed), static (e, incoming) => new(e) { Id = incoming.Id });

        var outcome = await receiver.ReceiveAsync(Incoming("""{"reason":""}""") with { Name = nameof(Scrubbed) }, Cancellation);

        await ( outcome.Value is Done ).Should().BeTrue();
    }

    // The inbox of another subscription has nothing to say about it, and a rejected event isn't recorded.
    [Test]
    public async Task Should_Handle_An_Event_Once_Where_Its_Subscription_Has_An_Inbox()
    {
        var (control, crew) = (new MemoryInbox("control"), new MemoryInbox("crew"));
        await using var services = Services(collection => collection.AddSingleton<IEventInbox<OnLaunched.Message, Outcome>>(control).AddSingleton<IEventInbox<OnLaunched.Message, Outcome>>(crew));
        var receiver = Receiver(services);

        await receiver.ReceiveAsync(Incoming("""{"pad":""}"""), Cancellation);
        for (var i = 0; i < 2; i++) await ( ( await receiver.ReceiveAsync(Incoming("""{"pad":"39A"}"""), Cancellation) ).Value is Done ).Should().BeTrue();
        await receiver.ReceiveAsync(Incoming("""{"pad":"39A"}""") with { Id = "2" }, Cancellation);

        await services.GetRequiredService<Deliveries>().Handled.Select(handled => handled.Message.Id).Should().BeEquivalentTo(["1", "2"], CollectionOrdering.Matching);
        await control.Asked.Should().BeEmpty();
        await crew.Asked.Should().BeEquivalentTo(["1", "1", "2"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Not_Start_Without_A_Mediator()
    {
        await using var services = new ServiceCollection().AddOptions().Configure<JsonSerializerOptions>(options => options.TypeInfoResolverChain.Add(EventsContext.Default)).BuildServiceProvider();

        var thrown = await Assert.That(() => Receiver(services)).Throws<InvalidOperationException>();

        await thrown!.Message.Should().Contain("Keryx");
    }

    [Test]
    public async Task Should_Not_Start_With_An_Event_No_Message_Can_Be_Read_As()
    {
        await Create<IAnything>("System.NotSupportedException: The application receives Events.Consumers.Tests.EventReceiverTests+IAnything, but no JSON can be read as one: it is an interface or abstract");
        await Create<Ambiguous>("System.NotSupportedException: The application receives Events.Consumers.Tests.EventReceiverTests+Ambiguous, but no JSON can be read as one: several cases of the union are JSON objects");
        await Create<Uri>("System.NotSupportedException: No JSON context registered in the application's services has metadata for System.Uri");
        await Create<Classified>(null);
        await Create<Shape>(null);

        static async Task Create<TEvent>(string? expected)
            where TEvent : notnull
        {
            await using var services = Services();
            string? thrown = null;
            try
            {
                EventReceiver.Create<TEvent, Received<TEvent>>(services, "any", static (_, _) => throw new InvalidOperationException());
            }
            catch (Exception e)
            {
                thrown = $"{e.GetType()}: {e.Message}";
            }

            if (expected is null) await thrown.Should().BeNull();
            else await thrown!.Should().StartWith(expected);
        }
    }

    // System.Text.Json calls some of them not supported, and the others not valid.
    [Test]
    [Arguments("""{"sides":3}""")]
    [Arguments("""{"$type":"circle","sides":3}""")]
    [Arguments("""{"sides":3,"$type":"polygon"}""")]
    [Arguments("""{"sides":3,""")]
    public async Task Should_Reject_An_Event_That_Does_Not_Say_Which_Type_It_Is(string body)
    {
        await using var services = Services();
        var receiver = EventReceiver.Create<Shape, Received<Shape>>(services, "shape", static (_, _) => throw new InvalidOperationException());

        var outcome = await receiver.ReceiveAsync(Incoming(body) with { Name = "shape" }, Cancellation);

        await ( outcome.Value is Reject { Reason: RejectReasons.Unreadable } ).Should().BeTrue();
    }

    [Test]
    [Arguments("""{"title":"pad","main":{"sides":3},"others":[]}""")]
    [Arguments("""{"title":"pad","main":{"sides":3,"$type":"polygon"},"others":[]}""")]
    [Arguments("""{"title":"pad","main":{"$type":"polygon","sides":3},"others":[{"sides":3}]}""")]
    public async Task Should_Reject_An_Event_With_A_Part_That_Does_Not_Say_Which_Type_It_Is(string body)
    {
        await using var services = Services();
        var receiver = EventReceiver.Create<Drawing, Received<Drawing>>(services, "drawing", static (_, _) => throw new InvalidOperationException());

        var outcome = await receiver.ReceiveAsync(Incoming(body) with { Name = "drawing" }, Cancellation);

        await ( outcome.Value is Reject { Reason: RejectReasons.Unreadable } ).Should().BeTrue();
    }

    // The part is in one of the event's own derived types, or in a case of the union the event is.
    [Test]
    public async Task Should_Reject_An_Event_Whose_Derived_Type_Or_Case_Has_Such_A_Part()
    {
        await Rejects<Picture>("""{"$type":"framed","title":"pad","frame":{"sides":3}}""");
        await Rejects<Sketch>("""{"title":"pad","main":{"sides":3},"others":[]}""");

        static async Task Rejects<TEvent>(string body)
            where TEvent : notnull
        {
            await using var services = Services();
            var receiver = EventReceiver.Create<TEvent, Received<TEvent>>(services, "any", static (_, _) => throw new InvalidOperationException());

            var outcome = await receiver.ReceiveAsync(Incoming(body) with { Name = "any" }, Cancellation);

            await ( outcome.Value as Reject )!.Reason.Should().BeEqualTo(RejectReasons.Unreadable);
        }
    }

    // The same exception, and an event that could have been the reason. It is the application's converter all the same.
    [Test]
    public async Task Should_Not_Reject_An_Event_With_Derived_Types_The_Application_Fails_To_Read()
    {
        await using var services = Services(
            collection => collection.Configure<JsonSerializerOptions>(options => options.Converters.Add(new FailingConverter(() => new NotSupportedException("the list of pads is away"))))
        );
        var receiver = EventReceiver.Create<Drawing, Received<Drawing>>(services, "drawing", static (_, _) => throw new InvalidOperationException());

        await Assert.That(async () => await receiver.ReceiveAsync(Incoming("""{"title":"pad","main":{"$type":"polygon","sides":3},"others":[]}""") with { Name = "drawing" }, Cancellation)).Throws<NotSupportedException>();
    }

    // The message is fine, so a later delivery to a corrected application can work.
    [Test]
    [Arguments(typeof(InvalidOperationException))]
    [Arguments(typeof(NotSupportedException))]
    [Arguments(typeof(TimeoutException))]
    public async Task Should_Not_Reject_An_Event_The_Application_Fails_To_Read(Type exception)
    {
        await using var services = Services(
            collection => collection.Configure<JsonSerializerOptions>(options => options.Converters.Add(new FailingConverter(() => (Exception)Activator.CreateInstance(exception, "the list of pads is away")!)))
        );

        var thrown = await Assert.That(async () => await Receiver(services).ReceiveAsync(Incoming("""{"pad":"39A"}"""), Cancellation)).Throws<Exception>();

        await thrown!.GetType().Should().BeEqualTo(exception);
        await services.GetRequiredService<Deliveries>().Handled.Should().BeEmpty();
    }

    // What is wrong with the body can be in the message of the exception, which is for the log only.
    [Test]
    public async Task Should_Log_Why_An_Event_Can_Not_Be_Read()
    {
        var log = new LogOf<IEventReceiver>();
        await using var services = Services(collection => collection.AddSingleton<ILogger<IEventReceiver>>(log));

        var outcome = await Receiver(services).ReceiveAsync(Incoming("""{"pad":39}"""), Cancellation);

        await ( outcome.Value as Reject )!.Description.Should().BeEqualTo("System.Text.Json.JsonException");
        await log.Entries.Single().Level.Should().BeEqualTo(LogLevel.Error);
        await log.Entries.Single().Message.Should().BeEqualTo("The body of Launched (1) can't be read as the event");
        await log.Entries.Single().Exception!.Message.Should().Contain("$.pad");
    }

    private sealed class LogOf<T> : ILogger<T>
    {
        public ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Entries.Enqueue((logLevel, formatter(state, exception), exception));
    }

    private sealed class FailingConverter(Func<Exception> exception) : JsonConverter<string>
    {
        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw exception();

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
    }

    private static ServiceProvider Services(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddKeryx();
        services.AddEventsConsumersTestsValidators();
        services.AddSingleton<Deliveries>().AddScoped<Delivery>();
        services.AddReceivedEvent<Launched, OnLaunched.Message>().AddReceivedEvent<Scrubbed, OnScrubbed.Message>();
        services.Configure<JsonSerializerOptions>(
            options =>
            {
                options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.TypeInfoResolverChain.Add(EventsContext.Default);
            }
        );
        configure?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    // As the code of an event host makes it.
    private static IEventReceiver Receiver(IServiceProvider services) =>
        EventReceiver.Create<Launched, OnLaunched.Message>(
            services,
            nameof(Launched),
            static (e, incoming) => new(e) { Id = incoming.Id, Source = incoming.Source, Subscription = "crew", Time = incoming.Time, DeliveryCount = incoming.DeliveryCount }
        );

    private static IncomingEvent Incoming(string body) => new() { Id = "1", Name = nameof(Launched), Content = Encoding.UTF8.GetBytes(body) };

    public interface IAnything;

    // What the compiler warns about is what the test is for.
#pragma warning disable SYSLIB1227
    public readonly union Ambiguous(Launched, Scrubbed);
#pragma warning restore SYSLIB1227

    [JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
    public readonly union Classified(Launched, Scrubbed);

    [JsonPolymorphic]
    [JsonDerivedType(typeof(Polygon), "polygon")]
    public abstract record Shape;

    public sealed record Polygon(int Sides) : Shape;

    public sealed record Drawing(string Title, Shape Main, IReadOnlyList<Shape> Others);

    [JsonPolymorphic]
    [JsonDerivedType(typeof(Framed), "framed")]
    public record Picture(string Title);

    public sealed record Framed(string Title, Shape Frame) : Picture(Title);

    public readonly union Sketch(string, Drawing);
}
