namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     An event as one event host lists it.
/// </summary>
[PublicAPI]
public sealed record EventListing
{
    /// <summary>
    ///     The event's type.
    /// </summary>
    public required Type EventType { get; init; }

    /// <summary>
    ///     The event's name on the wire.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: <c>internal</c>,
    ///     <c>public-v2</c>.
    /// </summary>
    public required string DocumentName { get; init; }
}
