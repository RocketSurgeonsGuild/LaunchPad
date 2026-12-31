using System.Diagnostics.Metrics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Counts what is in every outbox of the application, for its metrics while something listens to them and for its health checks when they are
///     asked. It doesn't matter which instance sends the outbox, or whether one does.
/// </summary>
/// <remarks>
///     A meter asks for its gauges in a call that can't wait for a database, so they answer with what was counted last.
/// </remarks>
internal sealed partial class OutboxMonitor : BackgroundService
{
    private const string OutboxTag = "launchpad.outbox";

    // How many intervals an answer is good for while the next one doesn't come.
    private const int GoodFor = 3;

    private readonly Outbox[] _outboxes;
    private readonly Instrument[] _gauges;
    private readonly Meter _meter = EventsInstrumentation.CreateMeter();
    private readonly OutboxOptions _options;
    private readonly int _most;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxMonitor> _logger;

    public OutboxMonitor(IEnumerable<OutboxName> outboxes, IServiceProvider services, IOptions<OutboxOptions> options, IOptions<OutboxHealthOptions> healthOptions, TimeProvider timeProvider, ILogger<OutboxMonitor> logger)
    {
        _outboxes = [.. outboxes.Select(outbox => new Outbox(outbox.Name, services))];
        _options = options.Value;
        // One more than may wait, or the health check would never hear of it.
        _most = Math.Max(_options.MaxMeasured, healthOptions.Value.MaxWaiting is { } waiting and < int.MaxValue ? waiting + 1 : 0);
        _timeProvider = timeProvider;
        _logger = logger;
        _gauges =
        [
            _meter.CreateObservableGauge("launchpad.events.outbox.waiting", () => Measurements(static (backlog, _) => backlog.Waiting), "{event}", "Events that wait in the outbox to be sent."),
            _meter.CreateObservableGauge(
                "launchpad.events.outbox.oldest_age",
                () => Measurements(static (backlog, now) => backlog.OldestAge(now)?.TotalSeconds ?? 0),
                "s",
                "How long the event that is first in line in the outbox has waited."
            ),
            _meter.CreateObservableGauge("launchpad.events.outbox.refused", () => Measurements(static (backlog, _) => backlog.Refused), "{event}", "Events in the outbox that the broker refused."),
        ];
    }

    /// <summary>What is in an outbox, counted now unless that was done within <see cref="OutboxOptions.MeasuringInterval" />.</summary>
    public Task<OutboxBacklog> MeasureAsync(string outbox, CancellationToken cancellationToken) => MeasureAsync(_outboxes.Single(one => one.Name == outbox), cancellationToken);

    public override Task StartAsync(CancellationToken cancellationToken) =>
        // There is no database when the build starts the application to write its documents.
        DocumentBuild.IsRunning ? Task.CompletedTask : base.StartAsync(cancellationToken);

    public override void Dispose()
    {
        _meter.Dispose();
        foreach (var outbox in _outboxes) outbox.Turn.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // A listener can come at any time. Asking costs nothing.
            if (_gauges.Any(static gauge => gauge.Enabled)) await Task.WhenAll(_outboxes.Select(outbox => RefreshAsync(outbox, stoppingToken))).ConfigureAwait(false);
            await Task.Delay(_options.MeasuringInterval, _timeProvider, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task RefreshAsync(Outbox outbox, CancellationToken cancellationToken)
    {
        try
        {
            await MeasureAsync(outbox, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested || outbox.HasFailed)
        {
            // It is logged, or the application stops.
        }
    }

    private async Task<OutboxBacklog> MeasureAsync(Outbox outbox, CancellationToken cancellationToken)
    {
        await outbox.Turn.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (outbox.Last is { } last && _timeProvider.GetElapsedTime(last.At) < _options.MeasuringInterval) return last.Backlog;
            var at = _timeProvider.GetTimestamp();
            var backlog = await outbox.Store.MeasureAsync(_most, cancellationToken).ConfigureAwait(false);
            outbox.Last = new(backlog, at);
            outbox.HasFailed = false;
            return backlog;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            // An old answer is worse than none.
            outbox.Last = null;
            // Once, until it works again: whatever is wrong with the database, the sender says so too.
            if (!outbox.HasFailed) LogNotMeasured(e, outbox.Name);
            outbox.HasFailed = true;
            throw;
        }
        finally
        {
            outbox.Turn.Release();
        }
    }

    private IEnumerable<Measurement<T>> Measurements<T>(Func<OutboxBacklog, DateTimeOffset, T> value)
        where T : struct
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var outbox in _outboxes)
        {
            if (outbox.Last is { } last && _timeProvider.GetElapsedTime(last.At) < _options.MeasuringInterval * GoodFor) yield return new(value(last.Backlog, now), new KeyValuePair<string, object?>(OutboxTag, outbox.Name));
        }
    }

    [LoggerMessage(LogLevel.Warning, "The events in the outbox of {Outbox} could not be counted, so its metrics are missing until they can be")]
    private partial void LogNotMeasured(Exception exception, string outbox);

    private sealed record Measured(OutboxBacklog Backlog, long At);

    private sealed class Outbox(string name, IServiceProvider services)
    {
        private volatile Measured? _last;

        public string Name => name;

        // Not before somebody asks.
        public IOutboxStore Store => services.GetRequiredKeyedService<IOutboxStore>(name);

        public SemaphoreSlim Turn { get; } = new(1, 1);

        public Measured? Last { get => _last; set => _last = value; }

        public bool HasFailed { get; set; }
    }
}
