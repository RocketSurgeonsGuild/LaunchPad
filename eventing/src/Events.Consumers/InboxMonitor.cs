using System.Diagnostics.Metrics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Counts what is in every inbox of the application, for its metrics while something listens to them: whether old events are deleted, and how
///     many are kept. It doesn't matter which instance cleans the inbox, or whether one does.
/// </summary>
internal sealed partial class InboxMonitor : IInboxMonitor, IDisposable
{
    private const string InboxTag = "launchpad.inbox";

    private readonly StoreCount<InboxContents>[] _inboxes;
    private readonly Instrument[] _gauges;
    private readonly Meter _meter = EventsInstrumentation.CreateMeter();
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<InboxMonitor> _logger;

    public InboxMonitor(IEnumerable<InboxName> inboxes, IServiceProvider services, IOptions<InboxOptions> options, TimeProvider timeProvider, ILogger<InboxMonitor> logger)
    {
        var most = options.Value.MaxMeasured;
        _inboxes =
        [
            .. inboxes.Select(
                // The store not before somebody asks.
                inbox => new StoreCount<InboxContents>(
                    inbox.Name,
                    options.Value.MeasuringInterval,
                    timeProvider,
                    token => services.GetRequiredKeyedService<IInboxStore>(inbox.Name).MeasureAsync(most, token),
                    LogNotMeasured
                )
            ),
        ];
        _timeProvider = timeProvider;
        _logger = logger;
        _gauges =
        [
            _meter.CreateObservableGauge("launchpad.events.inbox.remembered", () => Measurements(static (contents, _) => contents.Remembered), "{event}", "Events the inbox remembers as handled."),
            _meter.CreateObservableGauge(
                "launchpad.events.inbox.oldest_age",
                () => Measurements(static (contents, now) => contents.OldestAge(now)?.TotalSeconds ?? 0),
                "s",
                "How long ago the event was handled that the inbox remembers the longest."
            ),
        ];
    }

    // A listener can come at any time. Asking costs nothing.
    public Task MeasureAsync(TimeSpan next, CancellationToken cancellationToken) =>
        _gauges.Any(static gauge => gauge.Enabled) ? Task.WhenAll(_inboxes.Select(inbox => inbox.RefreshAsync(next, cancellationToken))) : Task.CompletedTask;

    public void Dispose()
    {
        _meter.Dispose();
        foreach (var inbox in _inboxes) inbox.Dispose();
    }

    private IEnumerable<Measurement<T>> Measurements<T>(Func<InboxContents, DateTimeOffset, T> value)
        where T : struct
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var inbox in _inboxes)
        {
            if (inbox.Last is { } contents) yield return new(value(contents, now), new KeyValuePair<string, object?>(InboxTag, inbox.Name));
        }
    }

    [LoggerMessage(LogLevel.Warning, "The events in the inbox of {Inbox} could not be counted, so its metrics are missing until they can be")]
    private partial void LogNotMeasured(Exception exception, string inbox);
}
