using System.Collections.Concurrent;
using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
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
        // The two that are fine are handled at the same time, for which there are places only once both of the others wait.
        var both = new Meeting();
        var handler = new Handler { OnHandled = id => id.StartsWith("fine", StringComparison.Ordinal) ? both.Join() : Task.CompletedTask };
        using var host = await Start(broker, handler, options => options.MaxConcurrentEvents = 2);

        await Send(broker, "fails-1", "fails-2", "fine-1", "fine-2");

        await new[] { ( await broker.Settlement() ).MessageId, ( await broker.Settlement() ).MessageId }.Should().BeEquivalentTo(["fine-1", "fine-2"]);
        await handler.Handled.Should().BeEquivalentTo(["fails-1", "fails-2", "fine-1", "fine-2"]);
        // Those that wait are still this instance's, and are given back at once when it stops.
        await broker.AllSettled.Count.Should().BeEqualTo(2);
        await host.StopAsync(Cancellation);
        await broker.AllSettled.Select(settled => $"{settled.MessageId} {settled.Outcome} {settled.DeliveryCount}")
                    .Should()
                    .BeEquivalentTo(["fine-1 completed 1", "fine-2 completed 1", "fails-1 abandoned 1", "fails-2 abandoned 1"]);
    }

    // As before there were places for them, and as with more than there are places.
    [Test]
    [Arguments(true, 100, 2)]
    [Arguments(false, 3, 5)]
    public async Task Should_Stop_Taking_Events_When_Too_Many_Wait(bool counts, int waiting, int expected)
    {
        using var broker = new FakeServiceBus();
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var settledBefore = -1;
        var handler = new Handler
        {
            OnHandled = id =>
            {
                if (id == "fine") settledBefore = broker.AllSettled.Count;
                return Task.CompletedTask;
            },
        };
        using var host = await Start(broker, handler, options => (options.MaxConcurrentEvents, options.CountWaitingEvents, options.MaxWaitingEvents, options.RetryDelay) = (2, counts, waiting, TimeSpan.FromSeconds(5)), time);

        await Send(broker, [.. Enumerable.Range(1, expected).Select(i => $"fails-{i}"), "fine"]);
        // None comes back while the others are still taken, as the clock stands still.
        await Wait.Until(() => handler.Handled.Count >= expected, Cancellation);
        await Wait.Until(() => settledBefore >= 0, time, Cancellation);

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
        // The first two are handled at the same time, however slow the machine is.
        var (both, handled) = (new Meeting(), 0);
        var handler = new Handler { Takes = TimeSpan.FromMilliseconds(20), OnHandled = _ => Interlocked.Increment(ref handled) <= 2 ? both.Join() : Task.CompletedTask };
        using var host = await Start(broker, handler, options => (options.MaxConcurrentEvents, options.RetryDelay) = (2, TimeSpan.FromMilliseconds(30)));

        await Send(broker, [.. Enumerable.Range(1, 20).Select(i => $"again-{i}")]);
        for (var i = 0; i < 40; i++) await broker.Settlement();

        await broker.AllSettled.Count(settled => settled.Outcome == "completed").Should().BeEqualTo(20);
        await handler.MostAtATime.Should().BeEqualTo(2);
        await host.StopAsync(Cancellation);
    }

    // One for each delivery, and nothing of the event but what it is called.
    [Test]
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

    private static async Task<IHost> Start(FakeServiceBus broker, Handler handler, Action<AzureServiceBusOptions> configure, TimeProvider? time = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddSingleton(time ?? TimeProvider.System);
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

    /// <summary>Two that wait for each other.</summary>
    private sealed class Meeting
    {
        private readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _here;

        public Task Join()
        {
            if (Interlocked.Increment(ref _here) == 2) _both.SetResult();
            return _both.Task;
        }
    }

    /// <summary>Asks for another delivery of what fails, and once of what is to come again.</summary>
    private sealed class Handler : IEventReceiver
    {
        private readonly Lock _lock = new();
        private int _running;

        public ConcurrentQueue<string> Handled { get; } = [];

        public TimeSpan Takes { get; init; }

        public int MostAtATime { get; private set; }

        /// <summary>What the handling of an event waits for.</summary>
        public Func<string, Task> OnHandled { get; init; } = _ => Task.CompletedTask;

        public async ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken)
        {
            lock (_lock) MostAtATime = Math.Max(MostAtATime, ++_running);
            Handled.Enqueue(incoming.Id);
            await OnHandled(incoming.Id);
            await Task.Delay(Takes, cancellationToken);
            lock (_lock) _running--;
            return incoming.Id == "bad"
                ? new Reject("bad")
                : incoming.Id.StartsWith("fails", StringComparison.Ordinal) || ( incoming.Id.StartsWith("again", StringComparison.Ordinal) && incoming.DeliveryCount == 1 ) ? new Retry() : new Done();
        }
    }
}
