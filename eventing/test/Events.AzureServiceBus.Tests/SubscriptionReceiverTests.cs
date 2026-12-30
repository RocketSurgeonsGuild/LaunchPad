using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Messaging.ServiceBus;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

namespace Events.AzureServiceBus.Tests;

/// <summary>What the receiver does with one delivery when the client says something a broker can't be made to cause.</summary>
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

    // All that receiving needs. The code of an event host adds the publisher too, and so does EventsJoint, but nothing here asks for it.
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

    [JsonSerializable(typeof(RocketLaunched))]
    private sealed partial class EventsContext : JsonSerializerContext;
}
