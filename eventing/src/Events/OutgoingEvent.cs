namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     A published event on its way to a broker: its JSON, and what the outbox kept of its publish.
/// </summary>
[PublicAPI]
public sealed record OutgoingEvent
{
    /// <summary>
    ///     The ID of the publish, the same each time the event is sent.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     The event's name on the wire.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     When the event was published, in UTC.
    /// </summary>
    public required DateTimeOffset Time { get; init; }

    /// <summary>
    ///     The W3C <c>traceparent</c> of the publish, or null when it was part of no trace.
    /// </summary>
    public string? TraceParent { get; init; }

    /// <summary>
    ///     The W3C <c>tracestate</c> that goes with <see cref="TraceParent" />, or null.
    /// </summary>
    public string? TraceState { get; init; }

    /// <summary>
    ///     The event as JSON, in UTF-8.
    /// </summary>
    public required ReadOnlyMemory<byte> Content { get; init; }
}
