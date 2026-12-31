using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.Tests;

/// <summary>
///     The two kinds of events that don't leave the outbox: one that can't be sent, which is reported and never given up, and one the broker
///     refused, which the application can list and send again until it is deleted.
/// </summary>
public class StuckEventTests
{
    private readonly FakeTimeProvider _time = new(new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
    private readonly TestLogs _logs = new();
    private readonly MemoryOutbox _outbox;

    public StuckEventTests() => _outbox = new(_time);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    private IEnumerable<string> Errors => _logs.Messages(LogLevel.Error);

    // An application that starts for each run of a timer would never count to three, so the outbox does it. A second one goes on where the first was.
    [Test]
    public async Task Should_Report_An_Event_Once_When_It_Failed_Too_Often()
    {
        _outbox.Add("Launched", "1", "2");
        var broker = new MemoryBroker(events => events[0].StartsWith("held", StringComparison.Ordinal) ? new(events.Count) : throw new TimeoutException("the broker is away"));

        for (var run = 1; run <= 6; run++)
        {
            using var host = Build(broker, options => options.ReportAttempts = 3);
            _outbox.Add("Held", $"held {run}");
            await host.Sender().SendAllAsync(Cancellation);
            await Errors.Count().Should().BeEqualTo(run < 3 ? 0 : 1);
            _time.Advance(TimeSpan.FromMinutes(1));
        }

        await Errors.Single()
                    .Should()
                    .StartWith($"Launched ({_outbox.Messages[0].EventId}) of Tests.LaunchEvents can't be sent: it failed 3 times and was published \"00:02:00\" ago.");
        // Neither dropped nor set aside, and the events of another topic went on.
        await _outbox.Waiting.Should().BeEquivalentTo(["1", "2"], CollectionOrdering.Matching);
        await _outbox.Messages.Select(message => message.Attempts).Should().BeEquivalentTo([6, 0], CollectionOrdering.Matching);
        await broker.Sent.Count.Should().BeEqualTo(6);
    }

    [Test]
    public async Task Should_Report_An_Event_That_Is_Too_Old_At_Its_First_Failure()
    {
        using var host = Build(new MemoryBroker(_ => throw new TimeoutException("the broker is away")));
        _outbox.Add("Launched", "1");
        _time.Advance(TimeSpan.FromHours(1));

        await host.Sender().SendAllAsync(Cancellation);

        await Errors.Single().Should().Contain("it failed 1 times and was published \"01:00:00\" ago");
    }

    [Test]
    public async Task Should_Not_Report_An_Old_Event_That_Can_Be_Sent()
    {
        using var host = Build(new MemoryBroker());
        _outbox.Add("Launched", "1");
        _time.Advance(TimeSpan.FromDays(1));

        await host.Sender().SendAllAsync(Cancellation);

        await Errors.Should().BeEmpty();
        await _logs.Messages(LogLevel.Warning).Should().BeEmpty();
    }

    // Nothing sends it as long as no instance has its event host.
    [Test]
    public async Task Should_Report_An_Event_No_Instance_Knows()
    {
        using var host = Build(new MemoryBroker());
        _outbox.Add("Scrubbed", "1");
        _time.Advance(TimeSpan.FromHours(1));

        await host.Sender().SendAllAsync(Cancellation);

        await Errors.Single().Should().StartWith("Scrubbed (");
    }

    // The first event was in the way. The one behind it is another event, with its own attempts.
    [Test]
    public async Task Should_Report_The_Next_Event_Too()
    {
        var fails = true;
        using var host = Build(new MemoryBroker(_ => fails ? throw new TimeoutException("the broker is away") : new(1)), options => options.ReportAttempts = 1);
        _outbox.Add("Launched", "1");
        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(TimeSpan.FromMinutes(1));
        fails = false;
        await host.Sender().SendAllAsync(Cancellation);

        fails = true;
        _outbox.Add("Launched", "2");
        await host.Sender().SendAllAsync(Cancellation);

        await Errors.Count().Should().BeEqualTo(2);
        await Errors.Last().Should().Contain(_outbox.Messages.Single().EventId);
    }

    [Test]
    public async Task Should_Send_A_Refused_Event_Again_With_Its_Id()
    {
        List<string> ids = [];
        var refuses = true;
        var broker = new RecordingSender(
            events =>
            {
                ids.AddRange(events.Select(e => e.Id));
                return refuses ? throw new EventRefusedException("too large for the topic") : events.Count;
            }
        );
        using var host = Build(broker);
        _outbox.Add("Launched", "1");
        _outbox.Add("Launched", "2");
        await host.Sender().SendAllAsync(Cancellation);
        var refused = host.Services.GetRequiredService<IRefusedEvents>();
        var listed = await refused.ListAsync(cancellationToken: Cancellation);
        await listed.Select(message => message.RefusedReason).Should().BeEquivalentTo(["too large for the topic", "too large for the topic"]);
        await listed.All(message => message.RefusedAt == _time.GetUtcNow().UtcDateTime).Should().BeTrue();

        refuses = false;
        ids.Clear();
        await ( await refused.ResendAsync(listed[1].EventId, Cancellation) ).Should().BeTrue();
        await ( await refused.ResendAsync("another", Cancellation) ).Should().BeFalse();
        await host.Sender().SendAllAsync(Cancellation);

        await ids.Should().BeEquivalentTo([listed[1].EventId]);
        await ( await refused.ListAsync(cancellationToken: Cancellation) ).Single().EventId.Should().BeEqualTo(listed[0].EventId);
        await ( await refused.ResendAllAsync(Cancellation) ).Should().BeEqualTo(1);
        await host.Sender().SendAllAsync(Cancellation);
        await _outbox.Messages.Should().BeEmpty();
        await ( await refused.ResendAllAsync(Cancellation) ).Should().BeEqualTo(0);
    }

    [Test]
    [Arguments("")]
    [Arguments(null)]
    public async Task Should_Not_Send_All_Of_Them_When_The_Id_Is_Missing(string? eventId)
    {
        using var host = Build(new MemoryBroker());

        await Assert.That(() => host.Services.GetRequiredService<IRefusedEvents>().ResendAsync(eventId!, Cancellation)).Throws<ArgumentException>();
    }

    // The last page is the one that isn't full.
    [Test]
    public async Task Should_List_Refused_Events_Page_By_Page()
    {
        using var host = Build(new MemoryBroker(_ => throw new EventRefusedException("too large")));
        _outbox.Add("Launched", "1", "2", "3");
        await host.Sender().SendAllAsync(Cancellation);
        var refused = host.Services.GetRequiredService<IRefusedEvents>();

        var first = await refused.ListAsync(2, cancellationToken: Cancellation);
        var second = await refused.ListAsync(2, first[^1], Cancellation);

        await first.Concat(second).Select(message => message.Sequence).Should().BeEquivalentTo([1L, 2L, 3L], CollectionOrdering.Matching);
        await second.Count.Should().BeEqualTo(1);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Delete_Refused_Events_That_Are_Too_Old(bool inBackground)
    {
        using var host = Build(new MemoryBroker(_ => throw new EventRefusedException("too large")), options => options.SendInBackground = inBackground);
        _outbox.Add("Launched", Enumerable.Range(0, 250).Select(number => $"{number}"));
        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(TimeSpan.FromDays(20));
        _outbox.Add("Launched", "later");
        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(TimeSpan.FromDays(10) + TimeSpan.FromHours(1));

        // As the background service does, or a timer.
        if (inBackground) await host.StartAsync(Cancellation);
        else await host.Sender().SendAllAsync(Cancellation);
        await Wait.Until(() => _outbox.Messages.Count == 1, Cancellation);
        await host.StopAsync(Cancellation);

        await _logs.Messages(LogLevel.Information).Single(message => message.StartsWith("Deleted", StringComparison.Ordinal)).Should().BeEqualTo("Deleted 250 events from the outbox of launches that were refused more than \"30.00:00:00\" ago");
    }

    [Test]
    public async Task Should_Keep_Refused_Events_When_The_Application_Says_So()
    {
        using var host = Build(new MemoryBroker(_ => throw new EventRefusedException("too large")), options => options.RefusedRetention = null);
        _outbox.Add("Launched", "1");
        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(TimeSpan.FromDays(3650));

        await host.Sender().SendAllAsync(Cancellation);

        await _outbox.Messages.Should().HaveSingleItem();
    }

    // The first run after an upgrade can find very many of them.
    [Test]
    public async Task Should_Send_What_Waits_Between_Two_Batches_Of_Old_Events()
    {
        var refuses = true;
        var broker = new MemoryBroker(events => refuses ? throw new EventRefusedException("too large") : new(events.Count));
        using var host = Build(broker);
        _outbox.Add("Launched", Enumerable.Range(0, 250).Select(number => $"{number}"));
        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(TimeSpan.FromDays(31));
        refuses = false;
        var left = new List<int>();
        _outbox.Before = (question, _) =>
        {
            if (question != nameof(IOutboxStore.DeleteRefusedAsync)) return Task.CompletedTask;
            left.Add(broker.Sent.Count);
            _outbox.Add("Launched", $"while batch {left.Count} is deleted");
            return Task.CompletedTask;
        };

        await host.Sender().SendAllAsync(Cancellation);

        await left.Should().BeEquivalentTo([0, 1, 2], CollectionOrdering.Matching);
        await _outbox.Waiting.Should().BeEquivalentTo(["while batch 3 is deleted"]);
        await _logs.Of(LogLevel.Information).Count(message => message.StartsWith("Deleted 250 events", StringComparison.Ordinal)).Should().BeEqualTo(1);
    }

    // The sender looks once an hour, and one that can't delete goes on sending.
    [Test]
    public async Task Should_Go_On_Sending_When_Refused_Events_Can_Not_Be_Deleted()
    {
        var (tries, broker) = (0, new MemoryBroker());
        _outbox.Before = (question, _) => question != nameof(IOutboxStore.DeleteRefusedAsync) || ++tries < 0 ? Task.CompletedTask : throw new TimeoutException("the database is away");
        using var host = Build(broker);

        for (var minute = 0; minute <= 60; minute++)
        {
            _outbox.Add("Launched", $"{minute}");
            await host.Sender().SendAllAsync(Cancellation);
            _time.Advance(TimeSpan.FromMinutes(1));
        }

        await broker.Sent.Count.Should().BeEqualTo(61);
        await tries.Should().BeEqualTo(2);
        await _logs.Messages(LogLevel.Warning).Count(message => message.Contains("could not be deleted", StringComparison.Ordinal)).Should().BeEqualTo(2);
    }

    // The events wait for their delay, so this run doesn't even try. It isn't one that had nothing to send.
    [Test]
    public async Task Should_Say_At_The_End_Of_A_Run_That_Events_Are_Left()
    {
        const string left = "The outbox of launches still has events that could not be sent, and are tried again: Launched of Tests.LaunchEvents";
        var fails = true;
        using var host = Build(new MemoryBroker(events => fails ? throw new TimeoutException("the broker is away") : new(events.Count)), options => options.MaxRetryDelay = TimeSpan.FromMinutes(5));
        int said() => _logs.Messages(LogLevel.Warning).Count(message => message == left);

        await host.Sender().SendAllAsync(Cancellation);
        await said().Should().BeEqualTo(0);
        _outbox.Add("Launched", "1");
        await host.Sender().SendAllAsync(Cancellation);
        await said().Should().BeEqualTo(1);
        await host.Sender().SendAllAsync(Cancellation);
        await said().Should().BeEqualTo(2);

        // Another instance sends it, while this one would still wait before it tries again.
        fails = false;
        using (var other = Build(new MemoryBroker())) await other.Sender().SendAllAsync(Cancellation);
        await host.Sender().SendAllAsync(Cancellation);
        await said().Should().BeEqualTo(2);
        _time.Advance(TimeSpan.FromMinutes(5));
        await host.Sender().SendAllAsync(Cancellation);
        await said().Should().BeEqualTo(2);
    }

    private IHost Build(IEventSender broker, Action<OutboxOptions>? configure = null) => OutboxHost.Build(_outbox, broker, _logs, configure, _time);

    private sealed class RecordingSender(Func<IReadOnlyList<OutgoingEvent>, int> send) : IEventSender
    {
        public TimeSpan MaxSendDuration => TimeSpan.FromMilliseconds(500);

        public ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken) => new(send(events));
    }
}
