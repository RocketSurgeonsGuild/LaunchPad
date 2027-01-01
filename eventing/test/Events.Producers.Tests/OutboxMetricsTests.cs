#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.Tests;

/// <summary>What an application says about its outbox, whoever sends it: here nobody does until a test asks for it.</summary>
[NotInParallel]
public class OutboxMetricsTests
{
    private const string Waiting = "launchpad.events.outbox.waiting";
    private const string OldestAge = "launchpad.events.outbox.oldest_age";
    private const string Refused = "launchpad.events.outbox.refused";

    private static readonly TimeSpan _interval = new OutboxOptions().MeasuringInterval;

    private readonly WaitedClock _time = new(new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero));
    private readonly TestLogs _logs = new();
    private readonly MemoryOutbox _outbox;
    private int _measured;

    public OutboxMetricsTests() =>
        _outbox = new(_time)
        {
            Before = (method, _) =>
            {
                if (method == nameof(IOutboxStore.MeasureAsync)) Interlocked.Increment(ref _measured);
                return Task.CompletedTask;
            },
        };

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Say_What_Waits_And_What_Was_Refused()
    {
        using var metrics = new EventMetrics();
        using var host = await Start(new(contents => contents[0] == "bad" ? throw new EventRefusedException("too large") : new(contents.Count)));
        _outbox.Add("Launched", "bad");
        await host.Sender().SendAllAsync(Cancellation);
        _outbox.Add("Held", "1");
        await Measured(1);
        _time.Advance(_interval);
        await Measured(2);
        _outbox.Add("Held", "2", "3");
        _time.Advance(_interval);
        await Measured(3);

        await metrics.Now(Waiting).Should().BeEquivalentTo(["launches: 3"]);

        await metrics.Now(Refused).Should().BeEquivalentTo(["launches: 1"]);
        // It grows between two measurements too, as time does.
        await Age(metrics).Should().BeEqualTo(30);
        _time.Advance(TimeSpan.FromSeconds(1));
        await Age(metrics).Should().BeEqualTo(31);
        await metrics.Counted("launchpad.events.refusals").Should().BeEquivalentTo([$"{OutboxHost.EventHost} Launched: 1"]);

        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(_interval);
        await Measured(4);
        await metrics.Now(Waiting).Should().BeEquivalentTo(["launches: 0"]);
        await Age(metrics).Should().BeEqualTo(0);
        await metrics.Now(Refused).Should().BeEquivalentTo(["launches: 1"]);
    }

    // The broker is asked again as long as the outbox can't be told, and it is one event.
    [Test]
    public async Task Should_Count_A_Refused_Event_Once()
    {
        using var metrics = new EventMetrics();
        using var host = await Start(new(_ => throw new EventRefusedException("too large")));
        _outbox.Add("Launched", "1");
        _outbox.Before = static (method, _) => method == nameof(IOutboxStore.RefuseAsync) ? throw new TimeoutException("The database is away") : Task.CompletedTask;
        for (var i = 0; i < 2; i++) await Assert.That(() => host.Sender().SendAllAsync(Cancellation)).Throws<TimeoutException>();
        await metrics.Counted("launchpad.events.refusals").Should().BeEmpty();

        _outbox.Before = static (_, _) => Task.CompletedTask;
        await host.Sender().SendAllAsync(Cancellation);

        await metrics.Counted("launchpad.events.refusals").Should().BeEquivalentTo([$"{OutboxHost.EventHost} Launched: 1"]);
    }

    // The outbox is read once in an interval, however often the metrics are.
    [Test]
    public async Task Should_Read_The_Outbox_Only_While_Something_Listens()
    {
        using var host = await Start();
        await Rounds(1, 3);
        await _measured.Should().BeEqualTo(0);

        using (var metrics = new EventMetrics())
        {
            await Until(() => _measured == 1);
            for (var i = 0; i < 100; i++) metrics.Now(Waiting);
            await _measured.Should().BeEqualTo(1);
            await Until(() => _measured == 2);
        }

        // The third of those above, and one for each time it measured.
        await Rounds(6, 8);
        await _measured.Should().BeEqualTo(2);

        // The monitor comes round to look for a listener, and waits again.
        async Task Rounds(int from, int to)
        {
            for (var round = from; round <= to; round++)
            {
                await Measured(round);
                _time.Advance(_interval);
            }

            await Measured(to + 1);
        }
    }

    // No number is better than one that is not true any more.
    [Test]
    public async Task Should_Say_Nothing_While_The_Outbox_Can_Not_Be_Read()
    {
        using var metrics = new EventMetrics();
        using var host = await Start();
        await Until(() => metrics.Now(Waiting) is ["launches: 0"]);
        var works = _outbox.Before;

        _outbox.Before = async (method, token) =>
        {
            await works(method, token);
            if (method == nameof(IOutboxStore.MeasureAsync)) throw new InvalidOperationException("The database is away");
        };
        await Until(() => metrics.Now(Waiting) is []);
        var failures = _measured;
        await Until(() => _measured > failures + 2);

        await metrics.Now(OldestAge).Should().BeEmpty();
        await _logs.Messages(LogLevel.Warning).Should().BeEquivalentTo(["The events in the outbox of launches could not be counted, so its metrics are missing until they can be"]);
        _outbox.Before = works;
        await Until(() => metrics.Now(Waiting) is ["launches: 0"]);
    }

    // It is only slow, so the last answer is still good for a while. After that nobody knows.
    [Test]
    public async Task Should_Say_What_It_Counted_Last_While_It_Counts()
    {
        using var metrics = new EventMetrics();
        using var host = await Start();
        await Measured(1);
        var (asked, answer) = (new TaskCompletionSource(), new TaskCompletionSource());
        _outbox.Before = (method, _) =>
        {
            if (method != nameof(IOutboxStore.MeasureAsync)) return Task.CompletedTask;
            asked.TrySetResult();
            return answer.Task;
        };
        _time.Advance(_interval);
        await asked.Task.WaitAsync(Wait.Limit, Cancellation);
        await metrics.Now(Waiting).Should().BeEquivalentTo(["launches: 0"]);

        _time.Advance(_interval * 3);
        await metrics.Now(Waiting).Should().BeEmpty();

        answer.SetResult();
        await Until(() => metrics.Now(Waiting) is ["launches: 0"]);
    }

    // As an Azure Functions application does it from a timer: after a run what is left is counted, also when a health check has just asked, and a
    // health check doesn't make the number end before the next run.
    [Test]
    public async Task Should_Say_What_Was_Counted_Until_The_Next_Run_Without_The_Background_Services()
    {
        using var metrics = new EventMetrics();
        using var host = await Start(services: services => services.RemoveOutboxBackgroundServices());
        await host.Services.GetServices<IHostedService>().Select(service => service.GetType().Name).Where(name => name.StartsWith("Outbox", StringComparison.Ordinal)).Should().BeEmpty();
        var monitor = host.Services.GetRequiredService<IOutboxMonitor>();
        _outbox.Add("Launched", "1");
        await Check(host);

        await host.Sender().SendAllAsync(Cancellation);
        await monitor.MeasureAsync(TimeSpan.FromHours(1), Cancellation);
        await metrics.Now(Waiting).Should().BeEquivalentTo(["launches: 0"]);
        _time.Advance(TimeSpan.FromMinutes(1));
        await Check(host);
        _time.Advance(TimeSpan.FromHours(2));
        await metrics.Now(Waiting).Should().BeEquivalentTo(["launches: 0"]);
        _time.Advance(TimeSpan.FromHours(1));

        await metrics.Now(Waiting).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Tell_Two_Outboxes_Apart()
    {
        using var metrics = new EventMetrics();
        var other = new MemoryOutbox(_time);
        using var host = await Start(services: services => services.TryAddOutbox("returns", _ => other));
        _outbox.Add("Launched", "1");
        other.Add("Landed", "1", "2");
        other.Before = static (_, _) => throw new InvalidOperationException("The database is away");
        _time.Advance(TimeSpan.FromMinutes(6));

        var report = await Check(host);
        await report.Entries["outbox:launches"].Description!.Should().StartWith("The event that is first in line has waited for");
        await report.Entries["outbox:returns"].Description.Should().BeEqualTo("The outbox could not be read.");
        other.Before = static (_, _) => Task.CompletedTask;

        await Until(() => metrics.Now(Waiting) is ["launches: 1", "returns: 2"]);
    }

    [Test]
    [Arguments(0, 0, HealthStatus.Healthy)]
    [Arguments(3, 119, HealthStatus.Healthy)]
    [Arguments(3, 121, HealthStatus.Degraded)]
    [Arguments(4, 1, HealthStatus.Degraded)]
    public async Task Should_Report_An_Outbox_That_Falls_Behind(int waiting, int seconds, HealthStatus expected)
    {
        using var host = await Start(services: services => services.Configure<OutboxHealthOptions>(options => (options.MaxWaiting, options.MaxAge) = (3, TimeSpan.FromMinutes(2))));
        for (var i = 0; i < waiting; i++) _outbox.Add("Launched", $"{i}");
        _time.Advance(TimeSpan.FromSeconds(seconds));

        var report = await Check(host);
        await Check(host);

        await report.Status.Should().BeEqualTo(expected);
        await report.Entries.Keys.Should().BeEquivalentTo(["outbox:launches"]);
        await report.Entries["outbox:launches"].Data["waiting"].Should().BeEqualTo(waiting);
        // The second one had the answer of the first.
        await _measured.Should().BeEqualTo(1);
    }

    [Test]
    [Arguments(HealthStatus.Degraded)]
    [Arguments(HealthStatus.Unhealthy)]
    public async Task Should_Report_An_Outbox_That_Can_Not_Be_Read(HealthStatus status)
    {
        using var host = await Start(services: services => services.Configure<OutboxHealthOptions>(options => options.FailureStatus = status));
        _outbox.Before = static (_, _) => throw new InvalidOperationException("The database at db.internal is away");

        var report = await Check(host);
        await Check(host);

        await report.Status.Should().BeEqualTo(status);
        // A report can be open to everybody, so what is wrong is in the log only.
        await report.Entries["outbox:launches"].Exception.Should().BeNull();
        await report.Entries["outbox:launches"].Description.Should().BeEqualTo("The outbox could not be read.");
        await _logs.Of(LogLevel.Warning).Count(message => message.StartsWith("The events in the outbox of launches could not be counted", StringComparison.Ordinal)).Should().BeEqualTo(1);
        await _logs.Of(LogLevel.Error).Count(message => message.Contains("db.internal", StringComparison.Ordinal)).Should().BeEqualTo(0);
    }

    // A probe of Kubernetes has a second. What the database says later is there for the next one.
    [Test]
    public async Task Should_Not_Wait_For_A_Database_That_Hangs()
    {
        using var host = await Start();
        var answer = new TaskCompletionSource();
        _outbox.Before = (_, _) =>
        {
            _measured++;
            return answer.Task;
        };

        var check = Check(host);
        var limit = TimeSpan.FromMilliseconds(800);
        await Wait.Until(() => _time.Waits(limit) == 1, Cancellation);
        _time.Advance(limit);

        await ( await check ).Status.Should().BeEqualTo(HealthStatus.Degraded);
        answer.SetResult();
        await ( await Check(host) ).Status.Should().BeEqualTo(HealthStatus.Healthy);
        await _measured.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Count_As_Far_As_The_Health_Check_Needs()
    {
        using var host = await Start(configure: options => options.MaxMeasured = 2, services: services => services.Configure<OutboxHealthOptions>(options => options.MaxWaiting = 2));
        _outbox.Add("Launched", "1", "2", "3");

        await ( await Check(host) ).Entries["outbox:launches"].Description.Should().BeEqualTo("3 events wait to be sent, more than 2.");
    }

    // Events that were refused don't wait: the metric has them, and nothing gets better before somebody does something.
    [Test]
    public async Task Should_Not_Report_Refused_Events_As_Waiting()
    {
        using var host = await Start(new(_ => throw new EventRefusedException("too large")));
        _outbox.Add("Launched", "1");
        await host.Sender().SendAllAsync(Cancellation);
        _time.Advance(TimeSpan.FromDays(1));

        var report = await Check(host);

        await report.Status.Should().BeEqualTo(HealthStatus.Healthy);
        await report.Entries["outbox:launches"].Data["refused"].Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Count_No_Further_Than_It_May()
    {
        using var metrics = new EventMetrics();
        using var host = await Start(configure: options => options.MaxMeasured = 2);
        _outbox.Add("Launched", "1", "2", "3");

        await Until(() => metrics.Now(Waiting) is ["launches: 2"]);
    }

    private static double Age(EventMetrics metrics) => double.Parse(metrics.Now(OldestAge).Single()["launches: ".Length..]);

    private static Task<HealthReport> Check(IHost host) => host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(Cancellation);

    private async Task<IHost> Start(MemoryBroker? broker = null, Action<OutboxOptions>? configure = null, Action<IServiceCollection>? services = null)
    {
        var host = OutboxHost.Build(
            _outbox,
            broker ?? new(),
            _logs,
            options =>
            {
                options.SendInBackground = false;
                configure?.Invoke(options);
            },
            _time,
            collection =>
            {
                collection.AddHealthChecks();
                services?.Invoke(collection);
            }
        );
        await host.StartAsync(Cancellation);
        return host;
    }

    private Task Until(Func<bool> condition) => Wait.Until(condition, _time, Cancellation);

    /// <summary>Waits until the monitor is done for the time being, which it is when it waits for the next interval.</summary>
    private Task Measured(int times) => Wait.Until(() => _time.Waits(_interval) == times, Cancellation);
}
