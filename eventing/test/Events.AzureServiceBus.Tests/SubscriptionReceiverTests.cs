using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Messaging.ServiceBus;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>What the receiver does with one delivery when the client says something a broker can't be made to cause.</summary>
public partial class SubscriptionReceiverTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Not_Stop_A_Handler_For_A_Renewal_That_May_Work_The_Next_Time()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var receiver = Receiver(time);
        var (delivery, handler) = (new Delivery(time.GetUtcNow().AddSeconds(30)), new Handler());
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        _ = delivery.LoseLock(new ServiceBusException("Away.", ServiceBusFailureReason.ServiceCommunicationProblem));
        // The lock isn't over before that, and another renewal can still come.
        await Advance(time, 29);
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

    // The client stops renewing the lock when its callback returns.
    [Test]
    public async Task Should_Keep_The_Lock_Of_An_Event_That_Waits_Out_Of_The_Way()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var receiver = Receiver(time, options => options.RetryDelay = TimeSpan.FromMinutes(4));
        var (delivery, handler, locks) = (new Delivery(time.GetUtcNow().AddMinutes(1)), new Handler(), new Locks());
        handler.Finish.SetResult(new Retry());

        await receiver.HandleAsync(Subscription(handler), handler, delivery, new(1, locks)).WaitAsync(TimeSpan.FromSeconds(20));

        await Advance(time, 239);
        await delivery.Settled.Should().BeNull();
        await locks.Renewed.Should().BeGreaterThan(3);
        time.Advance(TimeSpan.FromSeconds(1));
        await Wait.Until(() => delivery.Settled is "abandoned", Cancellation);
    }

    [Test]
    public async Task Should_Leave_An_Event_That_Waits_To_The_Broker_When_Its_Lock_Is_Lost()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var receiver = Receiver(time, options => options.RetryDelay = TimeSpan.FromMinutes(4));
        var (delivery, handler) = (new Delivery(time.GetUtcNow().AddMinutes(1)), new Handler());
        var places = new WaitingPlaces(1, new Locks { Error = new ServiceBusException("Gone.", ServiceBusFailureReason.MessageLockLost) });
        handler.Finish.SetResult(new Retry());

        await receiver.HandleAsync(Subscription(handler), handler, delivery, places).WaitAsync(TimeSpan.FromSeconds(20));

        await Advance(time, 300);
        // Its place is free again.
        await Wait.Until(places.TryTake, Cancellation);
        await delivery.Settled.Should().BeNull();
    }

    // With no place left it waits where it was handled, as every event does when the application says so.
    [Test]
    public async Task Should_Hold_An_Event_That_Waits_Where_No_Place_Is_Left()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var receiver = Receiver(time, options => options.RetryDelay = TimeSpan.FromMinutes(4));
        var places = new WaitingPlaces(1, new Locks());
        var (first, second, handler) = (new Delivery(time.GetUtcNow().AddMinutes(10)), new Delivery(time.GetUtcNow().AddMinutes(10)), new Handler());
        handler.Finish.SetResult(new Retry());

        await receiver.HandleAsync(Subscription(handler), handler, first, places).WaitAsync(TimeSpan.FromSeconds(20));
        var handled = receiver.HandleAsync(Subscription(handler), handler, second, places);
        await Advance(time, 60);
        await handled.IsCompleted.Should().BeFalse();

        // Both are given back at once when the application stops.
        await receiver.StoppingAsync(CancellationToken.None);
        await receiver.StopAsync(CancellationToken.None);
        await first.Settled.Should().BeEqualTo("abandoned");
        await handled.WaitAsync(TimeSpan.FromSeconds(20));
        await second.Settled.Should().BeEqualTo("abandoned");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Say_When_A_Handler_Goes_On_After_Its_Time(bool stops)
    {
        var (time, log) = (new FakeTimeProvider(), new TestLogs());
        await using var receiver = Receiver(time, options => options.MaxHandlingTime = TimeSpan.FromMinutes(2), log.For<EventDeliveryHandler>());
        var (delivery, handler) = (new Delivery(DateTimeOffset.UtcNow.AddHours(1)), new Handler { IgnoresItsToken = !stops });
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        time.Advance(TimeSpan.FromMinutes(2));
        await handler.Token.IsCancellationRequested.Should().BeTrue();
        if (stops) await Wait.Until(() => log.Entries.Count == 1, Cancellation);
        time.Advance(TimeSpan.FromSeconds(5));

        await log.Entries.Count(record => record.Level == LogLevel.Error && record.Message.StartsWith("The handler of RocketLaunched (1) goes on although its time of \"00:02:00\" is over", StringComparison.Ordinal)).Should().BeEqualTo(stops ? 0 : 1);
        handler.Finish.TrySetResult(new Done());
        await receiver.DisposeAsync();
        await handled.WaitAsync(TimeSpan.FromSeconds(20));
    }

    // Whoever can read the queue isn't always who can read the log.
    [Test]
    public async Task Should_Give_A_Message_The_Type_Of_An_Exception_Only()
    {
        var log = new TestLogs();
        await using var receiver = Receiver(configure: options => options.RetryDelay = TimeSpan.Zero, log: log.For<EventDeliveryHandler>());
        var (failed, asked, failing, asking) = (new Delivery(DateTimeOffset.UtcNow.AddHours(1)), new Delivery(DateTimeOffset.UtcNow.AddHours(1)), new Handler(), new Handler());
        failing.Finish.SetException(new InvalidOperationException("Password=secret"));
        asking.Finish.SetResult(new Retry { Reason = "The pad is closed." });

        await receiver.HandleAsync(Subscription(failing), failing, failed);
        await receiver.HandleAsync(Subscription(asking), asking, asked);

        await failed.Reason.Should().BeEqualTo("System.InvalidOperationException");
        await asked.Reason.Should().BeEqualTo("The pad is closed.");
        await log.Entries.Any(record => record.Level == LogLevel.Error && record.Exception?.Message == "Password=secret").Should().BeTrue();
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

    // That the application stops is no reason to leave out what really went wrong.
    [Test]
    [Arguments("error")]
    [Arguments("timeout")]
    [Arguments("time")]
    [Arguments("lock")]
    public async Task Should_Say_What_A_Handler_Failed_With_While_The_Application_Stops(string reason)
    {
        var (time, log) = (new FakeTimeProvider(DateTimeOffset.UtcNow), new TestLogs());
        await using var receiver = Receiver(time, options => options.MaxHandlingTime = TimeSpan.FromMinutes(2), log.For<EventDeliveryHandler>());
        var (delivery, handler) = (new Delivery(time.GetUtcNow().AddHours(1)), new Handler { IgnoresItsToken = true });
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        // Two of them cancel the handler before the application stops, which it notices after that.
        if (reason is "time") time.Advance(TimeSpan.FromMinutes(2));
        if (reason is "lock") await delivery.LoseLock(new ServiceBusException("Gone.", ServiceBusFailureReason.MessageLockLost));
        await handler.Token.IsCancellationRequested.Should().BeEqualTo(reason is "time" or "lock");
        await receiver.DisposeAsync();
        await handler.Token.IsCancellationRequested.Should().BeTrue();
        Exception error = reason switch
        {
            "error" => new InvalidOperationException("The pad is gone."),
            // As HttpClient says it.
            "timeout" => new TaskCanceledException("The request was canceled.", new TimeoutException()),
            _ => new OperationCanceledException(handler.Token),
        };
        handler.Finish.SetException(error);
        await handled.WaitAsync(Wait.Limit);

        var entry = log.Entries.Single();
        await entry.Message.Should().BeEqualTo("RocketLaunched (1) could not be handled at delivery 1, while the application stops; the event is delivered again");
        await entry.Level.Should().BeEqualTo(LogLevel.Warning);
        await ReferenceEquals(entry.Exception, error).Should().BeTrue();
        // The broker has it already when the lock is lost.
        await delivery.Settled.Should().BeEqualTo(reason is "lock" ? null : "abandoned");
    }

    // A handler may take a while to end, in which its time or its lock ends too.
    [Test]
    [Arguments("")]
    [Arguments("time")]
    [Arguments("lock")]
    public async Task Should_Say_That_A_Handler_Was_Cancelled_As_The_Application_Stops(string endsLater)
    {
        var (time, log) = (new FakeTimeProvider(DateTimeOffset.UtcNow), new TestLogs());
        await using var receiver = Receiver(time, options => options.MaxHandlingTime = TimeSpan.FromMinutes(2), log.For<EventDeliveryHandler>());
        var (delivery, handler) = (new Delivery(time.GetUtcNow().AddHours(1)), new Handler { IgnoresItsToken = true });
        var handled = receiver.HandleAsync(Subscription(handler), handler, delivery);

        await receiver.DisposeAsync();
        await handler.Token.IsCancellationRequested.Should().BeTrue();
        if (endsLater is "time") time.Advance(TimeSpan.FromMinutes(2));
        if (endsLater is "lock") await delivery.LoseLock(new ServiceBusException("Gone.", ServiceBusFailureReason.MessageLockLost));
        handler.Finish.SetException(new OperationCanceledException(handler.Token));
        await handled.WaitAsync(Wait.Limit);

        var entry = log.Entries.Single();
        await entry.Message.Should().BeEqualTo("The handler of RocketLaunched (1) was cancelled, as the application stops; the event is delivered again");
        await entry.Level.Should().BeEqualTo(LogLevel.Warning);
        await entry.Exception.Should().BeNull();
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
        services.AddAzureServiceBusSubscription("RocketLaunched", "launch-control", "Tests.LaunchEvents", static _ => new Handler());

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await provider.GetServices<IHostedService>().Select(service => service.GetType().Name).Should().BeEquivalentTo(["InboxBackgroundService", "SubscriptionReceiver", "TopicCreator"]);
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventInbox<OnRocketLaunched.Message, Outcome>>().Subscription.Should().BeEqualTo("launch-control");
        await scope.ServiceProvider.GetService<IEventPublisher>().Should().BeNull();
    }

    private static SubscriptionReceiver Receiver(TimeProvider? time = null, Action<AzureServiceBusOptions>? configure = null, ILogger<EventDeliveryHandler>? log = null)
    {
        var options = new AzureServiceBusOptions();
        configure?.Invoke(options);
        time ??= TimeProvider.System;
        return new(
            Options.Create(options),
            [],
            [],
            new(Options.Create(options), time, log ?? NullLogger<EventDeliveryHandler>.Instance),
            new ServiceCollection().BuildServiceProvider(),
            time,
            NullLogger<SubscriptionReceiver>.Instance
        );
    }

    // What waits for the time goes on elsewhere, and has to begin its next wait before more of it passes.
    private static async Task Advance(FakeTimeProvider time, int seconds)
    {
        for (var i = 0; i < seconds; i++)
        {
            time.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(2);
        }
    }

    private static EventSubscription Subscription(IEventReceiver receiver) => new("RocketLaunched", "launch-control", "Tests.LaunchEvents", _ => receiver);

    private sealed class Handler : IEventReceiver
    {
        public TaskCompletionSource<Outcome> Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CancellationToken Token { get; private set; }

        public bool IgnoresItsToken { get; init; }

        public async ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            return await Finish.Task.WaitAsync(IgnoresItsToken ? CancellationToken.None : cancellationToken);
        }
    }

    private sealed class Locks : ServiceBusReceiver
    {
        public int Renewed { get; private set; }

        public Exception? Error { get; init; }

        public override Task RenewMessageLockAsync(ServiceBusReceivedMessage message, CancellationToken cancellationToken = default)
        {
            Renewed++;
            return Error is { } ? Task.FromException(Error) : Task.CompletedTask;
        }
    }

    private sealed class Delivery(DateTimeOffset lockedUntil) : ProcessMessageEventArgs(
        ServiceBusModelFactory.ServiceBusReceivedMessage(BinaryData.FromString("{}"), "1", lockedUntil: lockedUntil, deliveryCount: 1),
        null!,
        CancellationToken.None
    )
    {
        public string? Settled { get; private set; }

        public object? Reason { get; private set; }

        public Task LoseLock(Exception exception) => OnMessageLockLostAsync(new(Message, exception));

        public override Task CompleteMessageAsync(ServiceBusReceivedMessage message, CancellationToken cancellationToken = default) => Settle("completed");

        public override Task AbandonMessageAsync(ServiceBusReceivedMessage message, IDictionary<string, object>? propertiesToModify = null, CancellationToken cancellationToken = default)
        {
            Reason = propertiesToModify?["launchpad_retryReason"];
            return Settle("abandoned");
        }

        private Task Settle(string how)
        {
            Settled = how;
            return Task.CompletedTask;
        }
    }

    [JsonSerializable(typeof(RocketLaunched))]
    private sealed partial class EventsContext : JsonSerializerContext;
}
