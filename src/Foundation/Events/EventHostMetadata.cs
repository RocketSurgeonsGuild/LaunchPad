namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What an event host sends. The endpoint an event host is mapped to carries it as metadata.
/// </summary>
/// <param name="name">The name of the event host.</param>
/// <param name="events">The events it lists, in the order it lists them.</param>
[PublicAPI]
public sealed class EventHostMetadata(string name, IReadOnlyList<EventListing> events)
{
    /// <summary>
    ///     The name of the event host.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     The events the host lists, in the order it lists them.
    /// </summary>
    public IReadOnlyList<EventListing> Events { get; } = events;
}
