using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     Listens to the metrics of events. The meters are those of the process, so a test that has one runs alone.
/// </summary>
internal sealed class EventMetrics : IDisposable
{
    private readonly MeterListener _listener = new();
    private readonly ConcurrentQueue<(string Name, string Tags, double Value)> _counted = [];
    private readonly ConcurrentQueue<(string Name, string Tags, double Value)> _asked = [];

    public EventMetrics()
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == EventsInstrumentation.Name) listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<int>(Add);
        _listener.SetMeasurementEventCallback<long>(Add);
        _listener.SetMeasurementEventCallback<double>(Add);
        _listener.Start();
    }

    /// <summary>What a counter has counted so far: the values of its tags, and how many.</summary>
    public IReadOnlyList<string> Counted(string name) =>
        [.. _counted.Where(one => one.Name == name).GroupBy(one => one.Tags).Select(group => $"{group.Key}: {group.Sum(one => one.Value)}").Order()];

    /// <summary>What a gauge says now, as an exporter asks it.</summary>
    public IReadOnlyList<string> Now(string name)
    {
        _asked.Clear();
        _listener.RecordObservableInstruments();
        return [.. _asked.Where(one => one.Name == name).Select(one => $"{one.Tags}: {one.Value}").Order()];
    }

    public void Dispose() => _listener.Dispose();

    private void Add<T>(Instrument instrument, T measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
        where T : struct
    {
        var values = string.Join(' ', tags.ToArray().Select(tag => tag.Value));
        ( instrument.IsObservable ? _asked : _counted ).Enqueue((instrument.Name, values, Convert.ToDouble(measurement)));
    }
}
