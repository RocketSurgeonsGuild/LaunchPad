using System.Collections.Concurrent;
using System.Diagnostics;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>The spans that ended since this was made. Listeners are the process's, so a test looks only at those of its own traces.</summary>
internal sealed class Spans : IDisposable
{
    private readonly ActivityListener _listener;

    /// <summary>Listens to the spans of events, and to those of other sources.</summary>
    public Spans(params string[] others)
    {
        _listener = new()
        {
            ShouldListenTo = source => source.Name == EventsInstrumentation.Name || others.Contains(source.Name),
            Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = All.Enqueue,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public ConcurrentQueue<Activity> All { get; } = [];

    /// <summary>The spans of one trace.</summary>
    public IEnumerable<Activity> Of(ActivityTraceId trace) => All.Where(span => span.TraceId == trace);

    public void Dispose() => _listener.Dispose();
}
