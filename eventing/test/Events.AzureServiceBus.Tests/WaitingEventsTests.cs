using System.Collections.Concurrent;
using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>What else an instance receives while events that failed wait for their next delivery.</summary>
public class WaitingEventsTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Handle_Another_Event_While_As_Many_As_It_Takes_At_A_Time_Wait()
    {
        using var broker = new FakeServiceBus();
        var handler = new Handler();
        using var host = await Start(broker, handler, options => options.MaxConcurrentEvents = 2);

        await Send(broker, "fails-1", "fails-2", "fine");

        await ( await broker.Settlement() ).MessageId.Should().BeEqualTo("fine");
        await handler.Handled.Should().BeEquivalentTo(["fails-1", "fails-2", "fine"]);
        // Those that wait are still this instance's, and are given back at once when it stops.
        await broker.AllSettled.Count.Should().BeEqualTo(1);
        await host.StopAsync(Cancellation);
        await broker.AllSettled.Select(settled => $"{settled.MessageId} {settled.Outcome} {settled.DeliveryCount}")
                    .Should()
                    .BeEquivalentTo(["fine completed 1", "fails-1 abandoned 1", "fails-2 abandoned 1"]);
    }

    // As before there were places for them, and as with more than there are places.
    [Test]
    [Category("RealTime")]
    [Arguments(true, 100, 2)]
    [Arguments(false, 3, 5)]
    public async Task Should_Stop_Taking_Events_When_Too_Many_Wait(bool counts, int waiting, int expected)
    {
        using var broker = new FakeServiceBus();
        var handler = new Handler();
        using var host = await Start(broker, handler, options => (options.MaxConcurrentEvents, options.CountWaitingEvents, options.MaxWaitingEvents, options.RetryDelay) = (2, counts, waiting, TimeSpan.FromSeconds(5)));
        // Long enough that none comes back while the others are still taken.
        var settledBefore = -1;
        handler.OnHandled = id =>
        {
            if (id == "fine") settledBefore = broker.AllSettled.Count;
        };

        await Send(broker, [.. Enumerable.Range(1, expected).Select(i => $"fails-{i}"), "fine"]);
        await Wait.Until(() => settledBefore >= 0, Cancellation);

        // It was taken once one of those that wait had been given back, and not before.
        await settledBefore.Should().BeGreaterThan(0);
        await handler.Handled.Take(expected).Should().BeEquivalentTo(Enumerable.Range(1, expected).Select(i => $"fails-{i}"));
        await host.StopAsync(Cancellation);
    }

    // No more handlers run at a time for it.
    [Test]
    public async Task Should_Not_Handle_More_At_A_Time_Than_It_Says()
    {
        using var broker = new FakeServiceBus();
        var handler = new Handler { Takes = TimeSpan.FromMilliseconds(20) };
        using var host = await Start(broker, handler, options => (options.MaxConcurrentEvents, options.RetryDelay) = (2, TimeSpan.FromMilliseconds(30)));

        await Send(broker, [.. Enumerable.Range(1, 20).Select(i => $"again-{i}")]);
        for (var i = 0; i < 40; i++) await broker.Settlement();

        await broker.AllSettled.Count(settled => settled.Outcome == "completed").Should().BeEqualTo(20);
        await handler.MostAtATime.Should().BeEqualTo(2);
        await host.StopAsync(Cancellation);
    }

    // One for each delivery, and nothing of the event but what it is called.
    [Test]
    // Alone, as EventMetrics hears the meters of the whole process.
    [NotInParallel]
    public async Task Should_Count_Deliveries_By_What_Became_Of_Them()
    {
        using var broker = new FakeServiceBus();
        using var metrics = new EventMetrics();
        using var host = await Start(broker, new(), options => options.RetryDelay = TimeSpan.FromMilliseconds(30));

        await Send(broker, "fine", "again", "bad");
        for (var i = 0; i < 4; i++) await broker.Settlement();
        await host.StopAsync(Cancellation);

        await metrics.Counted("launchpad.events.deliveries")
                     .Should()
                     .BeEquivalentTo(
                          [
                              "Tests.LaunchEvents RocketLaunched launch-control done: 2",
                              "Tests.LaunchEvents RocketLaunched launch-control reject: 1",
                              "Tests.LaunchEvents RocketLaunched launch-control retry: 1",
                          ]
                      );
    }

    private static async Task<IHost> Start(FakeServiceBus broker, Handler handler, Action<AzureServiceBusOptions> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddLogging();
        builder.Services.Configure<AzureServiceBusOptions>(options => (options.ConnectionString, options.AdministrationConnectionString, options.CreateTopics, options.RetryDelay) = (broker.ConnectionString, broker.AdministrationConnectionString, true, TimeSpan.FromMinutes(4))).Configure(configure);
        builder.Services.AddAzureServiceBusSubscription("RocketLaunched", "launch-control", "Tests.LaunchEvents", _ => handler);
        var host = builder.Build();
        await host.StartAsync(Cancellation);
        return host;
    }

    private static async Task Send(FakeServiceBus broker, params string[] ids)
    {
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await using var sender = client.CreateSender("RocketLaunched");
        foreach (var id in ids) await sender.SendMessageAsync(new("{}") { MessageId = id }, Cancellation);
    }

    /// <summary>Asks for another delivery of what fails, and once of what is to come again.</summary>
    private sealed class Handler : IEventReceiver
    {
        private readonly Lock _lock = new();
        private int _running;

        public ConcurrentQueue<string> Handled { get; } = [];

        public TimeSpan Takes { get; init; }

        public int MostAtATime { get; private set; }

        public Action<string>? OnHandled { get; set; }

        public async ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken)
        {
            lock (_lock) MostAtATime = Math.Max(MostAtATime, ++_running);
            Handled.Enqueue(incoming.Id);
            OnHandled?.Invoke(incoming.Id);
            await Task.Delay(Takes, cancellationToken);
            lock (_lock) _running--;
            return incoming.Id == "bad"
                ? new Reject("bad")
                : incoming.Id.StartsWith("fails", StringComparison.Ordinal) || ( incoming.Id.StartsWith("again", StringComparison.Ordinal) && incoming.DeliveryCount == 1 ) ? new Retry() : new Done();
        }
    }
}
