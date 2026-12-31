namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     One delivery of an event by a broker: its JSON, and what the message says about its publish.
/// </summary>
[PublicAPI]
public sealed record IncomingEvent
{
    /// <summary>
    ///     The ID of the publish, the same for every delivery of the event.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     The event's name on the wire, or null when the message doesn't say it.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    ///     Which application published the event, as a CloudEvents <c>source</c>, or null when the message doesn't say it.
    /// </summary>
    public string? Source { get; init; }

    /// <summary>
    ///     When the event was published, or null when the message doesn't say it.
    /// </summary>
    public DateTimeOffset? Time { get; init; }

    /// <summary>
    ///     How often the event was delivered to this subscription, this delivery included: 1 for the first.
    /// </summary>
    public int DeliveryCount { get; init; } = 1;

    /// <summary>
    ///     The W3C <c>traceparent</c> the message carries, or null.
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
