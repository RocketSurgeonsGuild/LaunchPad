namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     One publish of an event, as every transport gets it.
/// </summary>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
public sealed record PublishedEvent<TEvent>
    where TEvent : notnull
{
    /// <summary>
    ///     The ID of this publish, the same on every event host, so a receiver can tell that it has seen it before. A version 7 UUID, which sorts
    ///     by the time it was made.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     When the event was published, in UTC.
    /// </summary>
    public required DateTimeOffset Time { get; init; }

    /// <summary>
    ///     The event.
    /// </summary>
    public required TEvent Event { get; init; }
}
