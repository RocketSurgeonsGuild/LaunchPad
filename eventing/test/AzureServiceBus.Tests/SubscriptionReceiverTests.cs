using System.Text.Json;
using System.Text.Json.Serialization;

using Azure.Messaging.ServiceBus;

using Keryx;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AzureServiceBus;
using Rocket.Surgery.LaunchPad.EntityFramework.Events;
using Rocket.Surgery.LaunchPad.Events;

using ServerSentEvents.Tests.Contracts;

namespace AzureServiceBus.Tests;

/// <summary>What the receiver does with one delivery when the client says something a broker can't be made to cause, and what it can't start with.</summary>
public partial class SubscriptionReceiverTests
{
    [Test]
    public async Task Should_Not_Stop_A_Handler_For_A_Renewal_That_May_Work_The_Next_Time()
    {
        await using var receiver = Receiver();
        var (delivery, handler) = (new Delivery(DateTimeOffset.UtcNow.AddSeconds(30)), new Handler());
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        await delivery.LoseLock(new ServiceBusException("Away.", ServiceBusFailureReason.ServiceCommunicationProblem)).WaitAsync(TimeSpan.FromMilliseconds(200)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await handler.Token.IsCancellationRequested.Should().BeFalse();
        handler.Finish.SetResult(new Done());
        await handled;

        await delivery.Settled.Should().BeEqualTo("completed");
    }

    [Test]
    [Arguments(ServiceBusFailureReason.MessageLockLost, 30)]
    [Arguments(ServiceBusFailureReason.ServiceCommunicationProblem, 1)]
    public async Task Should_Stop_A_Handler_Whose_Event_Goes_To_Another(ServiceBusFailureReason reason, int lockedFor)
    {
        await using var receiver = Receiver();
        var (delivery, handler) = (new Delivery(DateTimeOffset.UtcNow.AddSeconds(lockedFor)), new Handler());
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        _ = delivery.LoseLock(new ServiceBusException("Gone.", reason));
        await handled.WaitAsync(TimeSpan.FromSeconds(20));

        await handler.Token.IsCancellationRequested.Should().BeTrue();
        // There is nothing to settle any more.
        await delivery.Settled.Should().BeNull();
    }

    // As when another service fails to start after this one has: the host is disposed, and never stopped.
    [Test]
    public async Task Should_Stop_Its_Handlers_When_It_Is_Disposed()
    {
        var receiver = Receiver();
        var (delivery, handler) = (new Delivery(DateTimeOffset.UtcNow.AddMinutes(1)), new Handler());
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        await receiver.DisposeAsync();
        await handled.WaitAsync(TimeSpan.FromSeconds(20));

        await delivery.Settled.Should().BeEqualTo("abandoned");
    }

    [Test]
    public async Task Should_Not_Start_With_An_Event_No_Message_Can_Be_Read_As()
    {
        await Create<IAnything>("System.NotSupportedException: The application receives AzureServiceBus.Tests.SubscriptionReceiverTests+IAnything, but no JSON can be read as one: it is an interface or abstract");
        await Create<Ambiguous>("System.NotSupportedException: The application receives AzureServiceBus.Tests.SubscriptionReceiverTests+Ambiguous, but no JSON can be read as one: several cases of the union are JSON objects");
        await Create<Classified>(null);
        await Create<Shape>(null);

        static async Task Create<TEvent>(string? expected)
            where TEvent : notnull
        {
            string? thrown = null;
            try
            {
                EventReceiver.Create<TEvent, Received<TEvent>>(Services(), "any", static (_, _) => throw new InvalidOperationException());
            }
            catch (Exception e)
            {
                thrown = $"{e.GetType()}: {e.Message}";
            }

            if (expected is null) await thrown.Should().BeNull();
            else await thrown!.Should().StartWith(expected);
        }
    }

    // System.Text.Json calls the first not supported, and the second not valid.
    [Test]
    [Arguments("""{"sides":3}""")]
    [Arguments("""{"$type":"circle","sides":3}""")]
    public async Task Should_Reject_An_Event_That_Does_Not_Say_Which_Type_It_Is(string body)
    {
        var receiver = EventReceiver.Create<Shape, Received<Shape>>(Services(), "shape", static (_, _) => throw new InvalidOperationException());

        var outcome = await receiver.ReceiveAsync(new() { Id = "1", Name = "shape", Content = BinaryData.FromString(body).ToMemory() }, CancellationToken.None);

        await ( outcome.Value is Reject { Reason: RejectReasons.Unreadable } ).Should().BeTrue();
    }

    // What an event host that only receives registers. The application's joints add the publisher, and an application without them can do without.
    [Test]
    public async Task Should_Be_Registered_Without_The_Publisher()
    {
        var services = new ServiceCollection();
        services.AddKeryx();
        services.AddDbContext<LaunchContext>(options => options.UseSqlite("Data Source=:memory:"));
        services.Configure<AzureServiceBusOptions>(options => options.ConnectionString = "Endpoint=sb://localhost;SharedAccessKeyName=none;SharedAccessKey=none");
        services.Configure<JsonSerializerOptions>(options => options.TypeInfoResolverChain.Add(EventsContext.Default));

        services.AddEventHost(new("LaunchReceipts", [new() { EventType = typeof(RocketLaunched), Name = "RocketLaunched", DocumentName = "internal", Direction = EventDirection.Receive }]));
        services.AddReceivedEvent<RocketLaunched, OnRocketLaunched.Message>();
        services.AddInboxEvent<LaunchContext, OnRocketLaunched.Message>("launch-control", "RocketLaunched");
        services.AddAzureServiceBusSubscription("RocketLaunched", "launch-control", static _ => new Handler());

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await provider.GetServices<IHostedService>().Select(service => service.GetType().Name).Should().BeEquivalentTo(["InboxBackgroundService", "SubscriptionReceiver", "TopicCreator"]);
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventInbox<OnRocketLaunched.Message, Outcome>>().Subscription.Should().BeEqualTo("launch-control");
        await scope.ServiceProvider.GetService<IEventPublisher>().Should().BeNull();
    }

    private static ServiceProvider Services() =>
        new ServiceCollection()
           .AddOptions()
           .Configure<JsonSerializerOptions>(options => options.TypeInfoResolverChain.Add(EventsContext.Default))
           .AddSingleton<ISender>(_ => throw new InvalidOperationException())
           .BuildServiceProvider();

    private static SubscriptionReceiver Receiver() =>
        new(
            Options.Create(new AzureServiceBusOptions()),
            [],
            [],
            new(Options.Create(new AzureServiceBusOptions()), TimeProvider.System, NullLogger<EventDeliveryHandler>.Instance),
            new ServiceCollection().BuildServiceProvider(),
            TimeProvider.System,
            NullLogger<SubscriptionReceiver>.Instance
        );

    private static EventSubscription Subscription(IEventReceiver receiver) => new("RocketLaunched", "launch-control", _ => receiver);

    private sealed class Handler : IEventReceiver
    {
        public TaskCompletionSource<Outcome> Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CancellationToken Token { get; private set; }

        public async ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            return await Finish.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class Delivery(DateTimeOffset lockedUntil) : ProcessMessageEventArgs(
        ServiceBusModelFactory.ServiceBusReceivedMessage(BinaryData.FromString("{}"), "1", lockedUntil: lockedUntil, deliveryCount: 1),
        null!,
        CancellationToken.None
    )
    {
        public string? Settled { get; private set; }

        public Task LoseLock(Exception exception) => OnMessageLockLostAsync(new(Message, exception));

        public override Task CompleteMessageAsync(ServiceBusReceivedMessage message, CancellationToken cancellationToken = default) => Settle("completed");

        public override Task AbandonMessageAsync(ServiceBusReceivedMessage message, IDictionary<string, object>? propertiesToModify = null, CancellationToken cancellationToken = default) =>
            Settle("abandoned");

        private Task Settle(string how)
        {
            Settled = how;
            return Task.CompletedTask;
        }
    }

    public interface IAnything;

    // What the compiler warns about is what the test is for.
#pragma warning disable SYSLIB1227
    public readonly union Ambiguous(RocketLaunched, CountdownHeld);
#pragma warning restore SYSLIB1227

    [JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
    public readonly union Classified(RocketLaunched, CountdownHeld);

    [JsonPolymorphic]
    [JsonDerivedType(typeof(Polygon), "polygon")]
    public abstract record Shape;

    public sealed record Polygon(int Sides) : Shape;

    [JsonSerializable(typeof(IAnything))]
    [JsonSerializable(typeof(Ambiguous))]
    [JsonSerializable(typeof(Classified))]
    [JsonSerializable(typeof(Shape))]
    private sealed partial class EventsContext : JsonSerializerContext;
}
