namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     One publish or push of an event, as every event host gets it.
/// </summary>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
public sealed record PublishedEvent<TEvent>
    where TEvent : notnull
{
    /// <summary>
    ///     The ID of this publish or push, the same on every event host that gets it, so a receiver can tell that it has seen it before. A version 7 UUID, which sorts
    ///     by the time it was made.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     When the event was published, in UTC.
    /// </summary>
    public required DateTimeOffset Time { get; init; }

    /// <summary>
    ///     The trace the event was published in, as a W3C <c>traceparent</c>, or null when there was none. A transport that has a place for it
    ///     sends it with the event, so that what a receiver does belongs to the same trace.
    /// </summary>
    public string? TraceParent { get; init; }

    /// <summary>
    ///     The W3C <c>tracestate</c> that goes with <see cref="TraceParent" />, or null.
    /// </summary>
    public string? TraceState { get; init; }

    /// <summary>
    ///     The object the application passed to its publish, or null when it passed none or pushed the event. An outbox that sends the event later has to keep what it
    ///     needs of it.
    /// </summary>
    public EventPublishOptions? Options { get; init; }

    /// <summary>
    ///     The event.
    /// </summary>
    public required TEvent Event { get; init; }
}
