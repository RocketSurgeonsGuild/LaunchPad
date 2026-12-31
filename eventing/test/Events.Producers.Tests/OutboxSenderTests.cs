using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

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
        var (outbox, logs) = (new MemoryOutbox(), new TestLogs());
        // As a broker's client packs a request: up to the event that doesn't fit.
        var broker = new MemoryBroker(events => events[0] == "too large" ? throw new EventRefusedException("too large for the topic") : new(events.TakeWhile(e => e != "too large").Count()));
        outbox.Add("Launched", "1", "too large", "3");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "3"], CollectionOrdering.Matching);
        await outbox.Messages.Single().RefusedReason.Should().BeEqualTo("too large for the topic");
        await logs.Messages(LogLevel.Error).Single().Should().Contain(outbox.Messages.Single().EventId);
    }

    // A failed send says nothing about the event, and nothing about the events of another topic.
    [Test]
    public async Task Should_Keep_An_Event_That_Could_Not_Be_Sent()
    {
        var (outbox, logs, isAway) = (new MemoryOutbox(), new TestLogs(), true);
        var broker = new MemoryBroker(events => isAway && events[0] == "launched" ? throw new TimeoutException("the broker is away") : new(events.Count));
        outbox.Add("Launched", "launched");
        outbox.Add("Held", "held");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["held"]);
        await outbox.Waiting.Should().BeEquivalentTo(["launched"]);
        await logs.Messages(LogLevel.Error).Should().BeEmpty();
        await logs.Messages(LogLevel.Warning).Count().Should().BeEqualTo(2);
        await logs.Messages(LogLevel.Warning).First().Should().Contain("Launched of Tests.LaunchEvents could not be sent");
        await logs.Messages(LogLevel.Warning).Last().Should().BeEqualTo("The outbox of launches still has events that could not be sent, and are tried again: Launched of Tests.LaunchEvents");

        isAway = false;
        await host.StartAsync(Cancellation);
        await Wait.Until(() => outbox.Messages.Count == 0, Cancellation);
        await host.StopAsync(Cancellation);
        await broker.Sent.Should().BeEquivalentTo(["held", "launched"], CollectionOrdering.Matching);
    }

    // Whoever sends everything doesn't wait for the broker. The events it could not send fill a batch, so asking for more has to leave them out.
    [Test]
    public async Task Should_End_While_The_Broker_Is_Away()
    {
        // It stands still, or a second after the failure the broker would be asked again.
        var time = new FakeTimeProvider();
        var (outbox, logs) = (new MemoryOutbox(time), new TestLogs());
        var broker = new MemoryBroker(events => events[0].StartsWith("held", StringComparison.Ordinal) ? new(events.Count) : throw new TimeoutException("the broker is away"));
        outbox.Add("Launched", "1", "2", "3", "4", "5", "6", "7");
        outbox.Add("Held", "held 1", "held 2", "held 3", "held 4");
        using var host = OutboxHost.Build(outbox, broker, logs, options => (options.BatchSize, options.MaxRetryDelay) = (3, TimeSpan.FromHours(1)), time);

        // On another thread, as nothing here ever waits: a sender that doesn't end would hold up the test.
        await Task.Run(() => host.Sender().SendAllAsync(Cancellation), Cancellation).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await outbox.Waiting.Should().BeEquivalentTo(["1", "2", "3", "4", "5", "6", "7"], CollectionOrdering.Matching);
        await broker.Sent.Should().BeEquivalentTo(["held 1", "held 2", "held 3", "held 4"], CollectionOrdering.Matching);
        // The failure, and that the run ended with it.
        await logs.Messages(LogLevel.Warning).Count().Should().BeEqualTo(2);
    }

    // A sender that says it sent more than it was given, or nothing at all, would lose events or never end.
    [Test]
    [Arguments(0)]
    [Arguments(3)]
    public async Task Should_Not_Believe_A_Sender_That_Can_Not_Be_Right(int says)
    {
        var (outbox, logs) = (new MemoryOutbox(), new TestLogs());
        outbox.Add("Launched", "1", "2");
        using var host = OutboxHost.Build(outbox, new MemoryBroker(_ => new(says)), logs);

        await host.Sender().SendAllAsync(Cancellation);

        await outbox.Waiting.Should().BeEquivalentTo(["1", "2"]);
        // The failure, and that the run ended with it.
        await logs.Messages(LogLevel.Warning).Count().Should().BeEqualTo(2);
    }

    // An instance of a newer version can have published it.
    [Test]
    public async Task Should_Leave_An_Event_It_Does_Not_Know()
    {
        var (outbox, broker, logs) = (new MemoryOutbox(), new MemoryBroker(), new TestLogs());
        outbox.Add("Scrubbed", "scrubbed");
        outbox.Add("Launched", "launched");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["launched"]);
        await outbox.Waiting.Should().BeEquivalentTo(["scrubbed"]);
        await logs.Messages(LogLevel.Warning).Count().Should().BeEqualTo(2);
        await logs.Messages(LogLevel.Warning).First().Should().Contain("which this instance has no event host for");
        await logs.Messages(LogLevel.Warning).Last().Should().BeEqualTo("The outbox of launches still has events that could not be sent, and are tried again: Scrubbed of Tests.LaunchEvents");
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

    // The broker takes one event at a time. While the first is on its way the lease ends, or gets too short for another send, and another
    // instance has it: that one reads the outbox now, and sending the rest would send them twice.
    [Test]
    [Arguments(60)]
    [Arguments(31)]
    public async Task Should_Stop_When_Another_Instance_Got_The_Lease_Between_Two_Sends(int firstSendTakes)
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time);
        var broker = new MemoryBroker(
            events =>
            {
                if (events[0] == "1")
                {
                    time.Advance(TimeSpan.FromSeconds(firstSendTakes));
                    outbox.GiveLeaseToAnother();
                }

                return new(1);
            }
        )
        { MaxSendDuration = TimeSpan.FromSeconds(30) };
        outbox.Add("Launched", "1", "2");
        outbox.Add("Held", "3");
        using var host = OutboxHost.Build(outbox, broker, configure: options => options.LeaseDuration = TimeSpan.FromMinutes(1), time: time);

        await host.Sender().SendAllAsync(Cancellation);
        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Waiting.Should().BeEquivalentTo(["2", "3"], CollectionOrdering.Matching);
        await outbox.LeasesTaken.Should().BeEqualTo(1);
        // It doesn't end a lease that is no longer its own.
        await outbox.Holder.HasValue.Should().BeTrue();
    }

    // A send that began with less of the lease than it may take could still be on its way when another instance sends.
    [Test]
    [Arguments(30, 1)]
    [Arguments(31, 2)]
    public async Task Should_Ask_For_The_Lease_Again_Before_A_Send_That_Could_Outlast_It(int firstSendTakes, int leases)
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time);
        List<int> taken = [];
        var broker = new MemoryBroker(
            events =>
            {
                taken.Add(outbox.LeasesTaken);
                if (events[0] == "1") time.Advance(TimeSpan.FromSeconds(firstSendTakes));
                return new(1);
            }
        )
        { MaxSendDuration = TimeSpan.FromSeconds(30) };
        outbox.Add("Launched", "1", "2");
        using var host = OutboxHost.Build(outbox, broker, configure: options => options.LeaseDuration = TimeSpan.FromMinutes(1), time: time);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "2"], CollectionOrdering.Matching);
        await taken.Should().BeEquivalentTo([1, leases], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(1, 1)]
    [Arguments(2, 2)]
    [Arguments(3, 4)]
    [Arguments(4, 8)]
    [Arguments(5, 16)]
    [Arguments(6, 30)]
    [Arguments(7, 30)]
    [Arguments(10_000, 30)]
    public async Task Should_Wait_Longer_After_Each_Failure(int failures, int seconds) =>
        await new OutboxOptions().RetryDelay(failures).Should().BeEqualTo(TimeSpan.FromSeconds(seconds));

    // The events of a topic wait for as long as the log says, and those of another don't.
    [Test]
    public async Task Should_Start_The_Delay_Of_A_Topic_Again_After_A_Success()
    {
        var (time, logs, sends, fails) = (new FakeTimeProvider(), new TestLogs(), 0, true);
        var outbox = new MemoryOutbox(time);
        var broker = new MemoryBroker(
            events =>
            {
                if (events[0] == "held") return new(1);
                sends++;
                return fails ? throw new TimeoutException("the broker is away") : new(1);
            }
        );
        outbox.Add("Launched", "1");
        using var host = OutboxHost.Build(outbox, broker, logs, options => options.MaxRetryDelay = new OutboxOptions().MaxRetryDelay, time);

        foreach (var delay in new[] { 1, 2, 4, 8, 16, 30, 30 })
        {
            var before = sends;
            await host.Sender().SendBatchAsync(Cancellation);
            await sends.Should().BeEqualTo(before + 1);
            await logs.Messages(LogLevel.Warning).Last().Should().EndWith($"\"{TimeSpan.FromSeconds(delay)}\"");

            time.Advance(TimeSpan.FromSeconds(delay) - TimeSpan.FromTicks(1));
            outbox.Add("Held", "held");
            await host.Sender().SendBatchAsync(Cancellation);
            await sends.Should().BeEqualTo(before + 1);
            await outbox.Waiting.Should().BeEquivalentTo(["1"]);
            time.Advance(TimeSpan.FromTicks(1));
        }

        fails = false;
        await host.Sender().SendBatchAsync(Cancellation);
        await outbox.Messages.Should().BeEmpty();
        fails = true;
        outbox.Add("Launched", "2");
        await host.Sender().SendBatchAsync(Cancellation);

        await logs.Messages(LogLevel.Warning).Last().Should().EndWith($"\"{TimeSpan.FromSeconds(1)}\"");
    }

    [Test]
    public async Task Should_Start_The_Delay_Of_The_Outbox_Again_After_A_Success()
    {
        var (time, logs, reads) = (new FakeTimeProvider(), new TestLogs(), 0);
        // The eighth time it can be read.
        var outbox = new MemoryOutbox(time) { Before = (question, _) => question == nameof(IOutboxStore.ReadAsync) && ++reads != 8 ? throw new TimeoutException("the database is away") : Task.CompletedTask };
        using var host = OutboxHost.Build(outbox, new MemoryBroker(), logs, options => options.MaxRetryDelay = new OutboxOptions().MaxRetryDelay, time);

        await host.StartAsync(Cancellation);
        await Wait.Until(() => logs.Messages(LogLevel.Error).Count() >= 9, time, Cancellation);
        await host.StopAsync(Cancellation);

        await logs.Messages(LogLevel.Error)
                  .Take(9)
                  .Select(message => TimeSpan.Parse(message[( message.LastIndexOf(' ') + 1 )..].Trim('"'), System.Globalization.CultureInfo.InvariantCulture).TotalSeconds)
                  .Should()
                  .BeEquivalentTo([1d, 2d, 4d, 8d, 16d, 30d, 30d, 1d, 2d], CollectionOrdering.Matching);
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

    // The holder can be gone, and an application with a short lease wants another to take over that much sooner.
    [Test]
    [Arguments(8, 2)]
    [Arguments(20, 5)]
    [Arguments(600, 5)]
    public async Task Should_Ask_For_The_Lease_Of_Another_Again_After_A_Part_Of_It(int lease, int seconds)
    {
        var outbox = new MemoryOutbox();
        using var host = OutboxHost.Build(outbox, new MemoryBroker(), configure: options => options.LeaseDuration = TimeSpan.FromSeconds(lease));
        outbox.GiveLeaseToAnother();

        await ( await host.Sender().SendBatchAsync(Cancellation) ).Should().BeEqualTo(TimeSpan.FromSeconds(seconds));
    }

    // Which instance sends is the first thing to know of an outbox that several could send. Once for each change, as it asks every second.
    [Test]
    public async Task Should_Say_When_It_Starts_And_Stops_Sending()
    {
        var (time, logs) = (new FakeTimeProvider(), new TestLogs());
        var outbox = new MemoryOutbox(time);
        using var host = OutboxHost.Build(outbox, new MemoryBroker(), logs, time: time);

        // Each is said at once, and not again.
        for (var i = 0; i < 2; i++)
        {
            await host.Sender().SendBatchAsync(Cancellation);
            await logs.Messages(LogLevel.Information).Should().BeEquivalentTo(["This instance sends the outbox of launches"]);
        }

        outbox.GiveLeaseToAnother();
        time.Advance(TimeSpan.FromMinutes(1));
        for (var i = 0; i < 2; i++)
        {
            await host.Sender().SendBatchAsync(Cancellation);
            await logs.Messages(LogLevel.Information).Should().BeEquivalentTo(["This instance sends the outbox of launches", "This instance no longer sends the outbox of launches"], CollectionOrdering.Matching);
        }
    }

    // An application that stops goes on stopping. The others wait for the whole lease then, which is worth a warning only where there is one.
    [Test]
    [Arguments(false, LogLevel.Warning, "The lease on the outbox of launches could not be given up; another instance takes over when it ends")]
    [Arguments(
        true,
        LogLevel.Information,
        "The database didn't say whether this instance has the lease on the outbox of launches, and it could not be given up; if it has, another instance takes over when it ends"
    )]
    public async Task Should_Say_That_It_Could_Not_Give_Up_The_Lease(bool inDoubt, LogLevel level, string message)
    {
        var logs = new TestLogs();
        var outbox = new MemoryOutbox();
        using var host = OutboxHost.Build(outbox, new MemoryBroker(), logs);
        if (!inDoubt) await host.Sender().SendBatchAsync(Cancellation);
        outbox.Before = (question, _) => question is nameof(IOutboxStore.TakeLeaseAsync) or nameof(IOutboxStore.ReleaseLeaseAsync) ? throw new TimeoutException($"{question} got no answer") : Task.CompletedTask;
        if (inDoubt) await Assert.That(() => host.Sender().SendBatchAsync(Cancellation)).Throws<TimeoutException>();

        await host.Sender().ReleaseAsync();

        var entry = logs.Entries.Single(entry => entry.Exception is { });
        await entry.Level.Should().BeEqualTo(level);
        await entry.Message.Should().BeEqualTo(message);
        await entry.Exception!.Message.Should().BeEqualTo("ReleaseLeaseAsync got no answer");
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

    // The broker takes one event at a time, so the batch is several sends. The host waits only a while for what stops with it.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_Another_Send_Of_The_Batch_When_It_Is_Stopped(bool inBackground)
    {
        var (started, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var outbox = new MemoryOutbox();
        var broker = new MemoryBroker(
            async _ =>
            {
                started.TrySetResult();
                await finish.Task;
                return 1;
            }
        );
        outbox.Add("Launched", "1", "2", "3");
        using var host = OutboxHost.Build(outbox, broker);
        using var timer = new CancellationTokenSource();
        var run = inBackground ? host.StartAsync(Cancellation) : host.Sender().SendAllAsync(timer.Token);
        await started.Task.WaitAsync(Cancellation);

        var stopped = inBackground ? host.StopAsync(Cancellation) : timer.CancelAsync();
        finish.SetResult();
        await stopped;

        // Whoever runs it learns that something was left.
        if (inBackground) await run;
        else await Assert.That(() => run).Throws<OperationCanceledException>();
        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Waiting.Should().BeEquivalentTo(["2", "3"], CollectionOrdering.Matching);
        await outbox.Holder.Should().BeNull();
    }

    // The first send took so long that the database is asked for the lease again, and the application stops while it answers or doesn't.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_Another_Send_When_It_Is_Stopped_While_It_Asks_For_The_Lease(bool answers)
    {
        var (time, asked, answer) = (new FakeTimeProvider(), new TaskCompletionSource(), new TaskCompletionSource());
        var outbox = new MemoryOutbox(time);
        var broker = new MemoryBroker(
            _ =>
            {
                time.Advance(TimeSpan.FromSeconds(31));
                return new(1);
            }
        )
        { MaxSendDuration = TimeSpan.FromSeconds(30) };
        outbox.Add("Launched", "1", "2");
        outbox.Before = async (question, token) =>
        {
            if (question != nameof(IOutboxStore.TakeLeaseAsync) || outbox.LeasesTaken == 0) return;
            asked.TrySetResult();
            await ( answers ? answer.Task : answer.Task.WaitAsync(token) );
        };
        using var host = OutboxHost.Build(outbox, broker, time: time);
        using var stopping = new CancellationTokenSource();
        var run = host.Sender().SendAllAsync(stopping.Token);
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await stopping.CancelAsync();
        if (answers) answer.SetResult();

        await Assert.That(() => run.WaitAsync(TimeSpan.FromSeconds(30), Cancellation)).Throws<OperationCanceledException>();
        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Waiting.Should().BeEquivalentTo(["2"]);
        await outbox.Holder.Should().BeNull();
    }

    [Test]
    public async Task Should_Go_On_In_The_Background_After_The_Outbox_Could_Not_Be_Read()
    {
        var (outbox, broker, logs, failures) = (new MemoryOutbox(), new MemoryBroker(), new TestLogs(), 0);
        outbox.Before = (question, _) => question == nameof(IOutboxStore.ReadAsync) && failures++ < 3 ? throw new TimeoutException("the database is away") : Task.CompletedTask;
        outbox.Add("Launched", "1");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.StartAsync(Cancellation);
        await Wait.Until(() => outbox.Messages.Count == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await logs.Messages(LogLevel.Error).Count().Should().BeEqualTo(3);
    }

    // However long the broker is away, the events are none the worse for it.
    [Test]
    public async Task Should_Keep_Every_Event_While_The_Broker_Is_Away()
    {
        var (outbox, logs, failures) = (new MemoryOutbox(), new TestLogs(), 0);
        var broker = new MemoryBroker(events => failures++ < 12 ? throw new TimeoutException("the broker is away") : new(events.Count));
        outbox.Add("Launched", "1", "2", "3", "4", "5");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.StartAsync(Cancellation);
        await Wait.Until(() => outbox.Messages.Count == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1", "2", "3", "4", "5"], CollectionOrdering.Matching);
        await logs.Messages(LogLevel.Error).Should().BeEmpty();
        await logs.Messages(LogLevel.Warning).Count().Should().BeEqualTo(12);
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
        await Wait.Until(() => outbox.Messages.Count == 0, Cancellation);
        await staying.StartAsync(Cancellation);

        await stopping.StopAsync(Cancellation);
        outbox.Add("Launched", "2");

        await Wait.Until(() => outbox.Messages.Count == 0, Cancellation);
        await staying.StopAsync(Cancellation);
        await first.Sent.Should().BeEquivalentTo(["1"]);
        await second.Sent.Should().BeEquivalentTo(["2"]);
    }

    // The lease ends by itself, so the events that were sent count as sent.
    [Test]
    public async Task Should_Not_Fail_When_It_Could_Not_Give_Up_The_Lease()
    {
        var (outbox, broker, logs) = (new MemoryOutbox(), new MemoryBroker(), new TestLogs());
        outbox.Before = (question, _) => question == nameof(IOutboxStore.ReleaseLeaseAsync) ? throw new TimeoutException("the database is away") : Task.CompletedTask;
        outbox.Add("Launched", "1");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await host.Sender().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["1"]);
        await outbox.Messages.Should().BeEmpty();
        await logs.Of(LogLevel.Warning).Single().Should().Contain("could not be given up");
    }

    // It most likely never had the lease, so that is no warning, and what the caller learns is why it couldn't send.
    [Test]
    public async Task Should_Say_Why_It_Could_Not_Send_When_The_Lease_Is_In_Doubt()
    {
        var (outbox, broker, logs) = (new MemoryOutbox(), new MemoryBroker(), new TestLogs());
        outbox.Before = (question, _) => question switch
        {
            nameof(IOutboxStore.TakeLeaseAsync) => throw new TimeoutException("no answer"),
            nameof(IOutboxStore.ReleaseLeaseAsync) => throw new InvalidOperationException("the database is away"),
            _ => Task.CompletedTask,
        };
        outbox.Add("Launched", "1");
        using var host = OutboxHost.Build(outbox, broker, logs);

        await Assert.That(() => host.Sender().SendAllAsync(Cancellation)).Throws<TimeoutException>();

        await broker.Sent.Should().BeEmpty();
        await logs.Of(LogLevel.Warning).Should().BeEmpty();
        await logs.Of(LogLevel.Information).Count(message => message.Contains("could not be given up", StringComparison.Ordinal)).Should().BeEqualTo(1);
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
