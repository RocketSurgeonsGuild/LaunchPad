using System.Diagnostics.Metrics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Counts what is in every outbox of the application, for its metrics while something listens to them and for its health checks when they are
///     asked. It doesn't matter which instance sends the outbox, or whether one does.
/// </summary>
internal sealed partial class OutboxMonitor : IOutboxMonitor, IDisposable
{
    private const string OutboxTag = "launchpad.outbox";

    private readonly StoreCount<OutboxBacklog>[] _outboxes;
    private readonly Instrument[] _gauges;
    private readonly Meter _meter = EventsInstrumentation.CreateMeter();
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxMonitor> _logger;

    public OutboxMonitor(IEnumerable<OutboxName> outboxes, IServiceProvider services, IOptions<OutboxOptions> options, IOptions<OutboxHealthOptions> healthOptions, TimeProvider timeProvider, ILogger<OutboxMonitor> logger)
    {
        // One more than may wait, or the health check would never hear of it.
        var most = Math.Max(options.Value.MaxMeasured, healthOptions.Value.MaxWaiting is { } waiting and < int.MaxValue ? waiting + 1 : 0);
        _outboxes =
        [
            .. outboxes.Select(
                // The store not before somebody asks.
                outbox => new StoreCount<OutboxBacklog>(
                    outbox.Name,
                    options.Value.MeasuringInterval,
                    timeProvider,
                    token => services.GetRequiredKeyedService<IOutboxStore>(outbox.Name).MeasureAsync(most, token),
                    LogNotMeasured
                )
            ),
        ];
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

    // A listener can come at any time. Asking costs nothing.
    public Task MeasureAsync(TimeSpan next, CancellationToken cancellationToken) =>
        _gauges.Any(static gauge => gauge.Enabled) ? Task.WhenAll(_outboxes.Select(outbox => outbox.RefreshAsync(next, cancellationToken))) : Task.CompletedTask;

    /// <summary>What is in an outbox, counted now unless that was done within <see cref="OutboxOptions.MeasuringInterval" />.</summary>
    public Task<OutboxBacklog> GetAsync(string outbox, CancellationToken cancellationToken) => _outboxes.Single(one => one.Name == outbox).GetAsync(cancellationToken);

    public void Dispose()
    {
        _meter.Dispose();
        foreach (var outbox in _outboxes) outbox.Dispose();
    }

    private IEnumerable<Measurement<T>> Measurements<T>(Func<OutboxBacklog, DateTimeOffset, T> value)
        where T : struct
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var outbox in _outboxes)
        {
            if (outbox.Last is { } backlog) yield return new(value(backlog, now), new KeyValuePair<string, object?>(OutboxTag, outbox.Name));
        }
    }

    [LoggerMessage(LogLevel.Warning, "The events in the outbox of {Outbox} could not be counted, so its metrics are missing until they can be")]
    private partial void LogNotMeasured(Exception exception, string outbox);
}
