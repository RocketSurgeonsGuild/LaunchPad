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

    /// <summary>
    ///     Whether the application sends the event over the host, or receives it.
    /// </summary>
    public EventDirection Direction { get; init; }

    /// <summary>
    ///     What the event says: the summary of its type's documentation.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Set when the event's type is <c>[Obsolete]</c>.
    /// </summary>
    public EventDeprecation? Deprecation { get; init; }

    /// <summary>
    ///     Where the event goes when the host has no <see cref="EventHostMetadata.Route" />: the name of its topic, for one.
    /// </summary>
    public string? Address { get; init; }

    /// <summary>
    ///     What only the transport knows about the event's own <see cref="Address" />, as the JSON of the document's <c>bindings</c>.
    /// </summary>
    [StringSyntax(StringSyntaxAttribute.Json)]
    public string? AddressBindings { get; init; }

    /// <summary>
    ///     What only the transport knows about how the event is sent or received, as the JSON of the document's <c>bindings</c>:
    ///     <c>{"x-servicebus":{"subscription":"billing"}}</c>.
    /// </summary>
    [StringSyntax(StringSyntaxAttribute.Json)]
    public string? Bindings { get; init; }

    /// <summary>
    ///     What only the transport knows about the message that carries the event, as the JSON of the document's <c>bindings</c>:
    ///     <c>{"x-sse":{"event":"RocketLaunched"}}</c>.
    /// </summary>
    [StringSyntax(StringSyntaxAttribute.Json)]
    public string? MessageBindings { get; init; }

    /// <summary>
    ///     What travels beside the event, as a JSON schema whose properties are the headers: the CloudEvents attributes, for one.
    /// </summary>
    [StringSyntax(StringSyntaxAttribute.Json)]
    public string? Headers { get; init; }
}
