using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>
///     What the sender does whatever the outbox is kept in and whatever broker takes the events. The tests of Entity Framework Core have what
///     needs a real database: its transactions, its locks, its clock and several processes.
/// </summary>
public class OutboxSenderTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_What_Waits_In_Its_Order_And_Delete_It()
    {
        var (outbox, broker) = (new MemoryOutbox(), new MemoryBroker());
        outbox.Add("Launched", "1", "2", "3", "4", "5", "6", "7");
        using var host = OutboxHost.Build(outbox, broker, configure: options => options.BatchSize = 3);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "2", "3", "4", "5", "6", "7"], CollectionOrdering.Matching);
        await outbox.Messages.Should().BeEmpty();
        await outbox.Holder.Should().BeNull();
    }

    [Test]
    public async Task Should_Say_When_To_Come_Back()
    {
        var outbox = new MemoryOutbox();
        outbox.Add("Launched", "1", "2", "3");
        using var host = OutboxHost.Build(outbox, new MemoryBroker(), configure: options => (options.BatchSize, options.PollingInterval) = (2, TimeSpan.FromSeconds(7)));

        // A full batch can have more behind it.
        await ( await host.Sender().SendBatchAsync(Cancellation) ).Should().BeEqualTo(TimeSpan.Zero);
        await ( await host.Sender().SendBatchAsync(Cancellation) ).Should().BeEqualTo(TimeSpan.FromSeconds(7));
        // It keeps the lease between two batches, and gives it up when it is told to.
        await outbox.Holder.HasValue.Should().BeTrue();
        await host.Sender().ReleaseAsync();
        await outbox.Holder.Should().BeNull();
    }

    [Test]
    public async Task Should_Send_The_Rest_When_The_Broker_Takes_Only_Some()
    {
        var (outbox, broker) = (new MemoryOutbox(), new MemoryBroker(events => new(Math.Min(events.Count, 2))));
        outbox.Add("Launched", "1", "2", "3", "4", "5");
        using var host = OutboxHost.Build(outbox, broker);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "2", "3", "4", "5"], CollectionOrdering.Matching);
        await outbox.Messages.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Set_Only_A_Refused_Event_Aside()
    {
        var (outbox, logs) = (new MemoryOutbox(), new MemoryLogs());
        // As a broker's client packs a request: up to the event that doesn't fit.
        var broker = new MemoryBroker(events => events[0] == "too large" ? throw new EventRefusedException("too large for the topic") : new(events.TakeWhile(e => e != "too large").Count()));
        outbox.Add("Launched", "1", "too large", "3");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "3"], CollectionOrdering.Matching);
        await outbox.Messages.Single().RefusedReason.Should().BeEqualTo("too large for the topic");
        await logs.Of(LogLevel.Error).Single().Should().Contain(outbox.Messages.Single().EventId);
    }

    // A failed send says nothing about the event, and nothing about the events of another topic.
    [Test]
    public async Task Should_Keep_An_Event_That_Could_Not_Be_Sent()
    {
        var (outbox, logs, isAway) = (new MemoryOutbox(), new MemoryLogs(), true);
        var broker = new MemoryBroker(events => isAway && events[0] == "launched" ? throw new TimeoutException("the broker is away") : new(events.Count));
        outbox.Add("Launched", "launched");
        outbox.Add("Held", "held");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["held"]);
        await outbox.Waiting.Should().BeEquivalentTo(["launched"]);
        await logs.Of(LogLevel.Error).Should().BeEmpty();
        await logs.Of(LogLevel.Warning).Single().Should().Contain("Launched of Tests.LaunchEvents could not be sent");

        isAway = false;
        await host.StartAsync(Cancellation);
        await OutboxHost.Until(() => outbox.Messages.Count == 0, Cancellation);
        await host.StopAsync(Cancellation);
        await broker.Sent.Should().BeEquivalentTo(["held", "launched"], CollectionOrdering.Matching);
    }

    // Whoever sends everything doesn't wait for the broker. The events it could not send fill a batch, so asking for more has to leave them out.
    [Test]
    public async Task Should_End_While_The_Broker_Is_Away()
    {
        var (outbox, logs) = (new MemoryOutbox(), new MemoryLogs());
        var broker = new MemoryBroker(events => events[0].StartsWith("held", StringComparison.Ordinal) ? new(events.Count) : throw new TimeoutException("the broker is away"));
        outbox.Add("Launched", "1", "2", "3", "4", "5", "6", "7");
        outbox.Add("Held", "held 1", "held 2", "held 3", "held 4");
        using var host = OutboxHost.Build(outbox, broker, logs, options => (options.BatchSize, options.MaxRetryDelay) = (3, TimeSpan.FromHours(1)));

        // On another thread, as nothing here ever waits: a sender that doesn't end would hold up the test.
        await Task.Run(() => host.Sender().SendAllAsync(Cancellation), Cancellation).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await outbox.Waiting.Should().BeEquivalentTo(["1", "2", "3", "4", "5", "6", "7"], CollectionOrdering.Matching);
        await broker.Sent.Should().BeEquivalentTo(["held 1", "held 2", "held 3", "held 4"], CollectionOrdering.Matching);
        await logs.Of(LogLevel.Warning).Count().Should().BeEqualTo(1);
    }

    // A sender that says it sent more than it was given, or nothing at all, would lose events or never end.
    [Test]
    [Arguments(0)]
    [Arguments(3)]
    public async Task Should_Not_Believe_A_Sender_That_Can_Not_Be_Right(int says)
    {
        var (outbox, logs) = (new MemoryOutbox(), new MemoryLogs());
        outbox.Add("Launched", "1", "2");
        using var host = OutboxHost.Build(outbox, new MemoryBroker(_ => new(says)), logs);

        await host.Sender().SendAllAsync(Cancellation);

        await outbox.Waiting.Should().BeEquivalentTo(["1", "2"]);
        await logs.Of(LogLevel.Warning).Count().Should().BeEqualTo(1);
    }

    // An instance of a newer version can have published it.
    [Test]
    public async Task Should_Leave_An_Event_It_Does_Not_Know()
    {
        var (outbox, broker, logs) = (new MemoryOutbox(), new MemoryBroker(), new MemoryLogs());
        outbox.Add("Scrubbed", "scrubbed");
        outbox.Add("Launched", "launched");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["launched"]);
        await outbox.Waiting.Should().BeEquivalentTo(["scrubbed"]);
        await logs.Of(LogLevel.Warning).Single().Should().Contain("Scrubbed");
    }

    // What the broker has taken isn't sent again only because the outbox could not be told.
    [Test]
    public async Task Should_Not_Send_Again_What_It_Could_Not_Delete()
    {
        var (outbox, broker, fails) = (new MemoryOutbox(), new MemoryBroker(), true);
        outbox.Before = (question, _) => fails && question == nameof(IOutboxStore.DeleteAsync) ? throw new TimeoutException("the database is away") : Task.CompletedTask;
        outbox.Add("Launched", "1");
        using var host = OutboxHost.Build(outbox, broker);

        for (var run = 0; run < 3; run++) await Assert.That(() => host.Sender().SendAllAsync(Cancellation)).Throws<TimeoutException>();
        fails = false;
        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Messages.Should().BeEmpty();
    }

    // The lease ended while the first events were on their way, and another instance reads the outbox now. Sending the rest would send them twice.
    [Test]
    public async Task Should_Stop_When_It_Lost_The_Lease()
    {
        var outbox = new MemoryOutbox();
        var broker = new MemoryBroker(
            async events =>
            {
                if (events[0] == "1")
                {
                    await Task.Delay(TimeSpan.FromSeconds(1.1), Cancellation);
                    outbox.GiveLeaseToAnother();
                }

                return 1;
            }
        );
        outbox.Add("Launched", "1", "2");
        outbox.Add("Held", "3");
        using var host = OutboxHost.Build(outbox, broker, configure: options => options.LeaseDuration = TimeSpan.FromSeconds(1));

        await host.Sender().SendAllAsync(Cancellation);
        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Waiting.Should().BeEquivalentTo(["2", "3"], CollectionOrdering.Matching);
        // It doesn't end a lease that is no longer its own.
        await outbox.Holder.HasValue.Should().BeTrue();
    }

    [Test]
    public async Task Should_Send_Nothing_While_Another_Instance_Has_The_Lease()
    {
        var (outbox, first, second) = (new MemoryOutbox(), new MemoryBroker(), new MemoryBroker());
        using var holding = OutboxHost.Build(outbox, first);
        using var waiting = OutboxHost.Build(outbox, second);
        await holding.Sender().SendBatchAsync(Cancellation);
        outbox.Add("Launched", "1");

        // A quarter of the lease, and five seconds at most.
        await ( await waiting.Sender().SendBatchAsync(Cancellation) ).Should().BeEqualTo(TimeSpan.FromSeconds(5));
        await second.Sent.Should().BeEmpty();

        await holding.Sender().ReleaseAsync();
        await waiting.Sender().SendBatchAsync(Cancellation);
        await second.Sent.Should().BeEquivalentTo(["1"]);
    }

    [Test]
    public async Task Should_Finish_What_It_Is_Sending_When_The_Application_Stops()
    {
        var (started, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var outbox = new MemoryOutbox();
        var broker = new MemoryBroker(
            async events =>
            {
                started.TrySetResult();
                await finish.Task;
                return events.Count;
            }
        );
        outbox.Add("Launched", "1");
        outbox.Add("Held", "2");
        using var host = OutboxHost.Build(outbox, broker);
        await host.StartAsync(Cancellation);
        await started.Task.WaitAsync(Cancellation);

        var stopped = host.StopAsync(Cancellation);
        await stopped.IsCompleted.Should().BeFalse();
        finish.SetResult();
        await stopped;

        // It is deleted, the next one isn't begun, and another instance can take over at once.
        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Waiting.Should().BeEquivalentTo(["2"]);
        await outbox.Holder.Should().BeNull();
    }

    [Test]
    public async Task Should_Go_On_In_The_Background_After_The_Outbox_Could_Not_Be_Read()
    {
        var (outbox, broker, logs, failures) = (new MemoryOutbox(), new MemoryBroker(), new MemoryLogs(), 0);
        outbox.Before = (question, _) => question == nameof(IOutboxStore.ReadAsync) && failures++ < 3 ? throw new TimeoutException("the database is away") : Task.CompletedTask;
        outbox.Add("Launched", "1");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.StartAsync(Cancellation);
        await OutboxHost.Until(() => outbox.Messages.Count == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await logs.Of(LogLevel.Error).Count().Should().BeEqualTo(3);
    }

    // However long the broker is away, the events are none the worse for it.
    [Test]
    public async Task Should_Keep_Every_Event_While_The_Broker_Is_Away()
    {
        var (outbox, logs, failures) = (new MemoryOutbox(), new MemoryLogs(), 0);
        var broker = new MemoryBroker(events => failures++ < 12 ? throw new TimeoutException("the broker is away") : new(events.Count));
        outbox.Add("Launched", "1", "2", "3", "4", "5");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.StartAsync(Cancellation);
        await OutboxHost.Until(() => outbox.Messages.Count == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "2", "3", "4", "5"], CollectionOrdering.Matching);
        await logs.Of(LogLevel.Error).Should().BeEmpty();
        await logs.Of(LogLevel.Warning).Count().Should().BeEqualTo(12);
    }

    // Both in one application: they take turns with one lease.
    [Test]
    public async Task Should_Send_Beside_The_Background_Service()
    {
        var (outbox, broker) = (new MemoryOutbox(), new MemoryBroker());
        using var host = OutboxHost.Build(outbox, broker);
        await host.StartAsync(Cancellation);

        for (var i = 0; i < 50; i++)
        {
            outbox.Add("Launched", $"{i}");
            await host.Sender().SendAllAsync(Cancellation);
        }

        await outbox.Messages.Should().BeEmpty();
        await host.StopAsync(Cancellation);
        await broker.Sent.Should().BeEquivalentTo(Enumerable.Range(0, 50).Select(i => $"{i}"), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Take_Over_At_Once_From_An_Instance_That_Stopped()
    {
        var (outbox, first, second) = (new MemoryOutbox(), new MemoryBroker(), new MemoryBroker());
        // The other one asks for the lease every quarter of a second, and could not have it for an hour.
        using var stopping = OutboxHost.Build(outbox, first, configure: options => options.LeaseDuration = TimeSpan.FromHours(1));
        using var staying = OutboxHost.Build(outbox, second, configure: options => options.LeaseDuration = TimeSpan.FromSeconds(1));
        outbox.Add("Launched", "1");
        await stopping.StartAsync(Cancellation);
        await OutboxHost.Until(() => outbox.Messages.Count == 0, Cancellation);
        await staying.StartAsync(Cancellation);

        await stopping.StopAsync(Cancellation);
        outbox.Add("Launched", "2");

        await OutboxHost.Until(() => outbox.Messages.Count == 0, Cancellation);
        await staying.StopAsync(Cancellation);
        await first.Sent.Should().BeEquivalentTo(["1"]);
        await second.Sent.Should().BeEquivalentTo(["2"]);
    }

    // The transport's own timeouts have to fit, or another instance sends while this one still does. The settings are checked when the
    // application starts, not when a timer first runs.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_When_A_Send_Can_Outlast_The_Lease(bool sendsInBackground)
    {
        using var host = OutboxHost.Build(
            new(),
            new MemoryBroker { MaxSendDuration = TimeSpan.FromSeconds(126) },
            configure: options => (options.LeaseDuration, options.SendInBackground) = (TimeSpan.FromSeconds(20), sendsInBackground)
        );

        var thrown = await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>();

        await thrown!.Message.Should().Contain("00:02:06").And.Contain("00:00:20").And.Contain("LeaseDuration");
    }
}
