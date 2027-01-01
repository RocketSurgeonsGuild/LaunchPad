using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>One event an event host lists with <c>[Sends&lt;T&gt;]</c> or <c>[Receives&lt;T&gt;]</c>.</summary>
/// <param name="Type">The event's type, fully qualified.</param>
/// <param name="Name">The event's name on the wire.</param>
/// <param name="DocumentName">The document of its audience and version on this host: <c>internal</c>, <c>public-v2</c>.</param>
/// <param name="IsObsolete">Whether the type, or the request it is received with, is <c>[Obsolete]</c>, so naming it warns.</param>
internal sealed record EventListingModel(string Type, string Name, string DocumentName, bool IsObsolete)
{
    /// <summary>The summary of the type's documentation, when the compilation has it.</summary>
    public string? Description { get; init; }

    /// <summary>The message and dates of an event that is <c>[Obsolete]</c> itself or through a type it is nested in.</summary>
    public EventDeprecationModel? Deprecation { get; init; }

    /// <summary>For an event the host receives: the application's request derived from <c>Received&lt;T&gt;</c>, fully qualified.</summary>
    public string? Request { get; init; }

    /// <summary>Whether the host receives the event; it sends it otherwise.</summary>
    public bool IsReceived => Request is { };
}

/// <summary>The <c>[Obsolete]</c> of an event, and the dates of its <c>[Deprecated]</c> when they are valid.</summary>
internal sealed record EventDeprecationModel(string? Message, string? Date, string? Sunset, string? Link);

/// <summary>A setting of an event host, or of an event it lists, that can't be read or asks for less than it says, and why (LPAD4012).</summary>
internal sealed record UnreadableSetting(string Host, string Setting, string Problem, LocationInfo? Location);

/// <summary>An event host whose code can be generated.</summary>
internal sealed record EventHostModel(
    string? Namespace,
    string Name,
    string FullyQualifiedName,
    string Accessibility,
    EventTransportKind Transport,
    string Route,
    EquatableArray<string> Policies,
    EquatableArray<string> Roles,
    EquatableArray<string> AuthenticationSchemes,
    bool AllowAnonymous,
    EquatableArray<EventListingModel> Events
)
{
    /// <summary>The host's name with its namespace, which an outbox keeps with an event and a receiver is known by.</summary>
    public string FullName => Namespace is null ? Name : $"{Namespace}.{Name}";

    /// <summary>The DbContext with the host's outbox, its inbox or both, fully qualified; null for a host that has neither.</summary>
    public string? DbContext { get; init; }

    /// <summary>Whether the DbContext's inbox records the events the host receives, so that each is handled once.</summary>
    public bool HasInbox { get; init; }

    /// <summary>The subscription the host receives its events from; null for a host that receives none.</summary>
    public string? Subscription { get; init; }

    /// <summary>The summary of the host's documentation.</summary>
    public string? Description { get; init; }

    /// <summary>The access rules on the host's class, which a client has to meet to connect.</summary>
    public EquatableArray<AccessRuleModel> AccessRules { get; init; } = EquatableArray<AccessRuleModel>.Empty;

    /// <summary>Whether the project references the package that asks access rules at an endpoint.</summary>
    public bool HasEndpointAccess { get; init; }

    /// <summary>Whether the project has access rules at all: it references the package that declares them.</summary>
    public bool HasAccessRules { get; init; }

    /// <summary>Whether the host gets an endpoint. One whose rules nothing would ask has none (LPAD6010).</summary>
    public bool HasEndpoint => AccessRules.IsEmpty || HasEndpointAccess;

    /// <summary>What the documents say a client needs: one of these sets of scopes, or an empty one where it only has to be signed in. None without a rule.</summary>
    public IEnumerable<IEnumerable<string>> RequiredScopes =>
        AccessRules.IsEmpty ? [] : ScopeAlternatives.Of(AccessRules).Alternatives is { IsEmpty: false } alternatives ? alternatives.Select(static scopes => scopes.AsEnumerable()) : [[]];

    /// <summary>The host's name as C# writes it: with an <c>@</c> when it is a keyword. A host is never nested or generic.</summary>
    public string Identifier => FullyQualifiedName[( FullyQualifiedName.LastIndexOfAny(['.', ':']) + 1 )..];
}

/// <summary>
///     An event host as it was read: the model its code is written from, and where things are, which only its diagnostics need
///     (as of an operation host, which has the same two parts).
/// </summary>
/// <param name="Host">The model, without a position.</param>
/// <param name="Location">Where its <c>[EventHost]</c> is.</param>
/// <param name="EventLocations">Where each of its events is listed, in the order of the model's.</param>
internal sealed record EventHostReading(EventHostModel Host, LocationInfo Location, EquatableArray<LocationInfo> EventLocations)
{
    /// <summary>The host's events, each with the place it is listed at.</summary>
    public IEnumerable<(EventListingModel Listing, LocationInfo Location)> Events => Host.Events.Zip(EventLocations, static (listing, location) => (listing, location));

    /// <summary>The events as the types JSON metadata is needed for: publishing one without it would throw for want of a <c>JsonTypeInfo</c>.</summary>
    public IEnumerable<(string Type, LocationInfo Location, string Host, string Member)> JsonTypes => Events.Select(z => (z.Listing.Type, z.Location, Host.Name, z.Listing.Name));
}

internal static class EventPackages
{
    /// <summary>The packages a host needs: what it does with its events, the transport as a sentence names it, the package, and a type the package has.</summary>
    /// <param name="transport">The host's transport.</param>
    /// <param name="sends">Whether it sends events.</param>
    /// <param name="receives">Whether it receives events.</param>
    public static (string Does, string Transport, string Package, string Type)[] Of(EventTransportKind transport, bool sends, bool receives) =>
        transport switch
        {
            EventTransportKind.ServerSentEvents => [("sends", "server-sent events", EventNames.ServerSentEventsPackage, EventNames.ServerSentEventsClients)],
            EventTransportKind.SignalR => [("sends", "SignalR", EventNames.SignalRPackage, EventNames.SignalREventHost)],
            EventTransportKind.AzureServiceBus =>
            [
                .. sends ? new[] { ("sends", "Azure Service Bus", EventNames.TopicPackage, EventNames.SenderExtensions), ("sends", "Azure Service Bus", EventNames.OutboxPackage, EventNames.OutboxExtensions) } : [],
                .. receives ? new[] { ("receives", "Azure Service Bus", EventNames.SubscriptionPackage, EventNames.SubscriptionExtensions) } : [],
            ],
            EventTransportKind.Unknown => [],
            _ => [],
        };
}
