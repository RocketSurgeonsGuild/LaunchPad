using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.Consumers.Tests;

/// <summary>What an application says about its inbox, whoever cleans it: here nobody does.</summary>
[NotInParallel]
public class InboxMetricsTests
{
    private const string Remembered = "launchpad.events.inbox.remembered";
    private const string OldestAge = "launchpad.events.inbox.oldest_age";

    private static readonly DateTimeOffset _start = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan _interval = new InboxOptions().MeasuringInterval;

    private readonly WaitedClock _time = new(_start);
    private readonly TestLogs _logs = new();
    private readonly Store _inbox = new();

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Say_How_Many_Events_Are_Remembered_And_For_How_Long()
    {
        using var metrics = new EventMetrics();
        using var host = await Start();
        await Measured(1);
        await metrics.Now(Remembered).Should().BeEquivalentTo(["launches: 0"]);
        await metrics.Now(OldestAge).Should().BeEquivalentTo(["launches: 0"]);

        _inbox.Contents = new(3, _start.UtcDateTime);
        _time.Advance(_interval);
        await Measured(2);

        await metrics.Now(Remembered).Should().BeEquivalentTo(["launches: 3"]);
        await metrics.Now(OldestAge).Should().BeEquivalentTo(["launches: 60"]);
        // It grows between two measurements too, as time does.
        _time.Advance(TimeSpan.FromSeconds(1));
        await metrics.Now(OldestAge).Should().BeEquivalentTo(["launches: 61"]);
        await _inbox.Most.Should().BeEqualTo(new InboxOptions().MaxMeasured);
    }

    [Test]
    public async Task Should_Read_The_Inbox_Only_While_Something_Listens()
    {
        using var host = await Start();
        await Measured(1);
        await _inbox.Measured.Should().BeEqualTo(0);

        using var metrics = new EventMetrics();
        _time.Advance(_interval);
        await Measured(2);
        for (var i = 0; i < 100; i++) metrics.Now(Remembered);

        await _inbox.Measured.Should().BeEqualTo(1);
    }

    // No number is better than one that is not true any more.
    [Test]
    public async Task Should_Say_Nothing_While_The_Inbox_Can_Not_Be_Read()
    {
        using var metrics = new EventMetrics();
        using var host = await Start();
        await Measured(1);

        _inbox.Error = new InvalidOperationException("The database is away");
        for (var round = 2; round < 5; round++)
        {
            _time.Advance(_interval);
            await Measured(round);
            await metrics.Now(Remembered).Should().BeEmpty();
        }

        await _logs.Messages(LogLevel.Warning).Should().BeEquivalentTo(["The events in the inbox of launches could not be counted, so its metrics are missing until they can be"]);
        _inbox.Error = null;
        _time.Advance(_interval);
        await Measured(5);
        await metrics.Now(Remembered).Should().BeEquivalentTo(["launches: 0"]);
    }

    // As an Azure Functions application does it from a timer.
    [Test]
    public async Task Should_Say_What_Was_Counted_Until_The_Next_Run_Without_The_Background_Services()
    {
        using var metrics = new EventMetrics();
        using var host = await Start(services => services.RemoveInboxBackgroundServices());
        await host.Services.GetServices<IHostedService>().Should().BeEmpty();
        var monitor = host.Services.GetRequiredService<IInboxMonitor>();

        await monitor.MeasureAsync(TimeSpan.FromHours(1), Cancellation);
        _time.Advance(TimeSpan.FromHours(2));
        await metrics.Now(Remembered).Should().BeEquivalentTo(["launches: 0"]);
        _time.Advance(TimeSpan.FromHours(1));

        await metrics.Now(Remembered).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Count_A_Repeat()
    {
        using var metrics = new EventMetrics();

        ReceivingInstrumentation.RecordRepeat("Launched", "pad-crew");
        ReceivingInstrumentation.RecordRepeat("Launched", "pad-crew");

        await metrics.Counted("launchpad.events.repeats").Should().BeEquivalentTo(["Launched pad-crew: 2"]);
    }

    private async Task<IHost> Start(Action<IServiceCollection>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Logging.AddProvider(_logs);
        builder.Services.AddSingleton<TimeProvider>(_time).Configure<InboxOptions>(options => options.CleanInBackground = false);
        builder.Services.TryAddInbox("launches", _ => _inbox);
        configure?.Invoke(builder.Services);
        var host = builder.Build();
        await host.StartAsync(Cancellation);
        return host;
    }

    /// <summary>Waits until the monitor is done for the time being, which it is when it waits for the next interval.</summary>
    private Task Measured(int times) => Wait.Until(() => _time.Waits(_interval) == times, Cancellation);

    private sealed class Store : IInboxStore
    {
        public InboxContents Contents { get; set; } = new(0, null);

        public Exception? Error { get; set; }

        public int Measured { get; private set; }

        public int Most { get; private set; }

        public Task VerifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken)
        {
            (Measured, Most) = (Measured + 1, most);
            return Error is { } error ? Task.FromException<InboxContents>(error) : Task.FromResult(Contents);
        }
    }
}
