namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service
///     (<see cref="EventHostServiceCollectionExtensions.AddEventHost" />), and the endpoint of a host that has one carries the same object as
///     metadata.
/// </summary>
/// <remarks>
///     It is what the AsyncAPI documents are written from, and it names nothing of theirs: a transport describes itself with it, so that the
///     package that writes the documents knows no transport. Every JSON text in it is an object.
/// </remarks>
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
    ///     The name of the event host with its namespace, which no other host of the application has. An outbox keeps it with an event, so that what
    ///     is in there is sent by the same host.
    /// </summary>
    public string FullName { get; init; } = name;

    /// <summary>
    ///     The events the host lists, in the order it lists them.
    /// </summary>
    public IReadOnlyList<EventListing> Events { get; } = events;

    /// <summary>
    ///     What the host is for: the summary of its documentation.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     The protocol a client speaks to get the host's events: <c>sse</c>, <c>wss</c>, <c>amqp</c>. A host without one is in no document.
    /// </summary>
    public string? Protocol { get; init; }

    /// <summary>
    ///     The server the host's events go through, when it isn't the application itself: a host name, in which <c>{name}</c> stands for what
    ///     only a deployment knows (<c>{namespace}.servicebus.windows.net</c>).
    /// </summary>
    public string? Server { get; init; }

    /// <summary>
    ///     The route of the endpoint the host's clients connect to, for a transport that has one. The documents state the route the endpoint is
    ///     mapped to, which can have a prefix in front of this one, and leave out a host whose endpoint the application doesn't map. Null for a
    ///     transport without an endpoint, whose events each have an <see cref="EventListing.Address" />.
    /// </summary>
    public string? Route { get; init; }

    /// <summary>
    ///     What only the transport knows about the endpoint, as the JSON of the document's <c>bindings</c>: <c>{"x-sse":{"method":"GET"}}</c>.
    /// </summary>
    [StringSyntax(StringSyntaxAttribute.Json)]
    public string? AddressBindings { get; init; }

    /// <summary>
    ///     Makes the <see cref="AddressBindings" /> from the services of the running application, for a transport whose clients have to know
    ///     something the application decides, such as the protocols of a hub. It is used in place of <see cref="AddressBindings" />.
    /// </summary>
    public Func<IServiceProvider, string>? AddressBindingsFactory { get; init; }

    /// <summary>
    ///     What a client needs to connect: every scope of one of these sets. Where the only set is empty, the rules name no scope: a client has to be
    ///     signed in, and may have to meet a policy. Null for a host that states no access rule. The documents publish it, and nothing is decided
    ///     by it.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>>? RequiredScopes { get; init; }

    /// <summary>
    ///     The authentication schemes the endpoint of a host with <see cref="RequiredScopes" /> takes, or none where it takes the application's
    ///     default ones. The documents use it too, and nothing is decided by it.
    /// </summary>
    public IReadOnlyList<string> AuthenticationSchemes { get; init; } = [];

    /// <summary>
    ///     Whether the host sends an event, which its outbox and what pushes to its clients ask for each event that is published.
    /// </summary>
    /// <typeparam name="TEvent">The event's type, as it is published.</typeparam>
    /// <returns>Whether the host lists the type with <c>[Sends]</c>.</returns>
    /// <exception cref="InvalidOperationException">The type says another name than the host has for it, under which nobody would get it.</exception>
    public bool Sends<TEvent>()
        where TEvent : IEvent
    {
        foreach (var listing in Events)
        {
            if (listing.Direction is not EventDirection.Send || listing.EventType != typeof(TEvent)) continue;
            return listing.Name == TEvent.EventName
                ? true
                : throw new InvalidOperationException(
                    $"{FullName} sends {typeof(TEvent)} as '{listing.Name}', but its EventName is '{TEvent.EventName}'; leave EventName to [Event], or give both the same name."
                );
        }

        return false;
    }
}
