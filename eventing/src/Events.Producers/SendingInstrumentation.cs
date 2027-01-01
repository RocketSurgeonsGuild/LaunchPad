using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The spans of publishing an event and of each event host that sends it, and the count of the events a broker refused
///     (<c>launchpad.events.refusals</c>). They belong to the activity source and the meter of
///     <see cref="EventsInstrumentation" />.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class SendingInstrumentation
{
    private static Counter<long> Refusals { get; } = EventsInstrumentation.Meter.CreateCounter<long>(
        "launchpad.events.refusals",
        "{event}",
        "Events that the broker refused, which stay in the outbox and are not sent again by themselves."
    );

    internal static void RecordRefusal(OutboxRoute route) =>
        Refusals.Add(1, new(EventsInstrumentation.EventHostTag, route.EventHost), new KeyValuePair<string, object?>(EventsInstrumentation.EventNameTag, route.EventName));

    /// <summary>
    ///     Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running
    ///     now, so an event that is sent later, or from a background service, stays in the trace of its publish.
    /// </summary>
    /// <param name="system">The transport, as <c>messaging.system</c>.</param>
    /// <param name="destination">What the event is sent to, as <c>messaging.destination.name</c>.</param>
    /// <param name="eventName">The event's name on the wire.</param>
    /// <param name="published">The event.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>The span, or null when nothing listens or the trace isn't sampled.</returns>
    public static Activity? StartSend<TEvent>(string system, string destination, string eventName, PublishedEvent<TEvent> published)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(published);
        return StartSend(system, destination, eventName, published.Id, published.TraceParent, published.TraceState);
    }

    /// <summary>
    ///     Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was
    ///     published in, however long ago that was, and not to the outbox that sends it.
    /// </summary>
    /// <param name="system">The transport, as <c>messaging.system</c>.</param>
    /// <param name="destination">What the event is sent to, as <c>messaging.destination.name</c>.</param>
    /// <param name="outgoing">The event.</param>
    /// <returns>The span, or null when nothing listens or the trace isn't sampled.</returns>
    public static Activity? StartSend(string system, string destination, OutgoingEvent outgoing)
    {
        ArgumentNullException.ThrowIfNull(outgoing);
        return StartSend(system, destination, outgoing.Name, outgoing.Id, outgoing.TraceParent, outgoing.TraceState);
    }

    private static Activity? StartSend(string system, string destination, string eventName, string id, string? traceParent, string? traceState)
    {
        if (!EventsInstrumentation.ActivitySource.HasListeners()) return null;

        _ = ActivityContext.TryParse(traceParent, traceState, out var parent);
        return EventsInstrumentation.ActivitySource.StartActivity(
            $"send {eventName}",
            ActivityKind.Client,
            parent,
            [
                new("messaging.system", system),
                new("messaging.operation.name", "send"),
                new("messaging.operation.type", "send"),
                new("messaging.destination.name", destination),
                new("messaging.message.id", id),
            ]
        );
    }

    internal static Activity? StartPublish(string operation, Type eventType, string id) =>
        EventsInstrumentation.ActivitySource.StartActivity(
            ActivityKind.Producer,
            tags:
            [
                new("messaging.operation.name", operation),
                new("messaging.operation.type", "create"),
                new("messaging.message.id", id),
                new("launchpad.event.type", eventType.FullName),
            ],
            name: $"{operation} {eventType.Name}"
        );
}
