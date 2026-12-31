using System.Collections.Concurrent;
using System.Diagnostics;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.AzureServiceBus.Tests;

/// <summary>The spans of events that ended since this was made.</summary>
internal sealed class Spans : IDisposable
{
    private readonly ActivityListener _listener;

    public Spans()
    {
        _listener = new()
        {
            ShouldListenTo = source => source.Name == EventsInstrumentation.Name,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = All.Enqueue,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public ConcurrentQueue<Activity> All { get; } = [];

    public void Dispose() => _listener.Dispose();
}
