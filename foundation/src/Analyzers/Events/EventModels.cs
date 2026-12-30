using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>What carries the events of an event host, as <c>EventTransport</c> says on <c>[EventHost]</c>.</summary>
internal enum EventTransportKind
{
    Unknown,
    ServerSentEvents,
    SignalR,
    AzureServiceBus,
}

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
///     (<see cref="HostReading" /> says why they are apart).
/// </summary>
/// <param name="Host">The model, without a position.</param>
/// <param name="Location">Where its <c>[EventHost]</c> is.</param>
/// <param name="EventLocations">Where each of its events is listed, in the order of the model's.</param>
internal sealed record EventHostReading(EventHostModel Host, LocationInfo Location, EquatableArray<LocationInfo> EventLocations)
{
    /// <summary>The host's events, each with the place it is listed at.</summary>
    public IEnumerable<(EventListingModel Listing, LocationInfo Location)> Events => Host.Events.Zip(EventLocations, static (listing, location) => (listing, location));
}

internal static class EventNames
{
    public const string Namespace = "Rocket.Surgery.LaunchPad.Events";
    public const string EventAttribute = Namespace + ".EventAttribute";
    public const string EventHostAttribute = Namespace + ".EventHostAttribute";
    public const string SendsAttribute = Namespace + ".SendsAttribute`1";
    public const string ReceivesAttribute = Namespace + ".ReceivesAttribute`1";

    /// <summary>The request an application derives from for each event it receives. It is in a package every transport that receives brings.</summary>
    public const string Received = Namespace + ".Received`1";
    public const string ReceivedEvent = Namespace + ".IReceivedEvent";

    /// <summary>The union a handler of a received event answers, and what makes the rejection of an invalid event.</summary>
    public const string Outcome = Namespace + ".Outcome";

    public const string ReceivedEventRejection = Namespace + ".ReceivedEventRejection";

    /// <summary>The package an event host over server-sent events needs, and the type that says it is referenced.</summary>
    public const string ServerSentEventsPackage = "Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents";

    public const string ServerSentEventsNamespace = "Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents";
    public const string ServerSentEventsClients = ServerSentEventsNamespace + ".ServerSentEventsClients";

    /// <summary>The package an event host over SignalR needs, and the type that says it is referenced.</summary>
    public const string SignalRPackage = "Rocket.Surgery.LaunchPad.Events.Producers.SignalR";

    public const string SignalRNamespace = "Rocket.Surgery.LaunchPad.Events.Producers.SignalR";
    public const string SignalREventHost = SignalRNamespace + ".SignalREventHost";

    /// <summary>The package an event host over Azure Service Bus needs to send events, and what its generated code calls.</summary>
    public const string TopicPackage = "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus";

    public const string TopicNamespace = "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus";
    public const string TopicExtensions = TopicNamespace + ".TopicServiceCollectionExtensions";

    /// <summary>The package an event host over Azure Service Bus needs to receive events, and what its generated code calls.</summary>
    public const string SubscriptionPackage = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus";

    public const string SubscriptionNamespace = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus";
    public const string SubscriptionExtensions = SubscriptionNamespace + ".SubscriptionServiceCollectionExtensions";

    /// <summary>The package with the outbox a host over a broker needs to send events, and what its generated code calls.</summary>
    public const string OutboxPackage = "Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework";

    public const string OutboxNamespace = "Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework";
    public const string OutboxExtensions = OutboxNamespace + ".OutboxServiceCollectionExtensions";

    /// <summary>The package with the inbox a host over a broker needs to handle each event it receives once, and what its generated code calls.</summary>
    public const string InboxPackage = "Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework";

    public const string InboxNamespace = "Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework";
    public const string InboxExtensions = InboxNamespace + ".InboxServiceCollectionExtensions";

    /// <summary>The namespace and the assembly of what both share: the tables in the model of a DbContext.</summary>
    public const string TablesNamespace = "Rocket.Surgery.LaunchPad.Events.EntityFramework";

    public const string TablesAssembly = "Rocket.Surgery.LaunchPad.Events.EntityFramework";

    /// <summary>The names of the assemblies of which one that has an event host over a broker references at least one.</summary>
    public static readonly string[] StoreAssemblies = [OutboxPackage, InboxPackage, TablesAssembly];

    /// <summary>The packages a host needs: what it does with its events, the transport as a sentence names it, the package, and a type the package has.</summary>
    /// <param name="transport">The host's transport.</param>
    /// <param name="sends">Whether it sends events.</param>
    /// <param name="receives">Whether it receives events.</param>
    public static (string Does, string Transport, string Package, string Type)[] Packages(EventTransportKind transport, bool sends, bool receives) =>
        transport switch
        {
            EventTransportKind.ServerSentEvents => [("sends", "server-sent events", ServerSentEventsPackage, ServerSentEventsClients)],
            EventTransportKind.SignalR => [("sends", "SignalR", SignalRPackage, SignalREventHost)],
            EventTransportKind.AzureServiceBus =>
            [
                .. sends ? new[] { ("sends", "Azure Service Bus", TopicPackage, TopicExtensions), ("sends", "Azure Service Bus", OutboxPackage, OutboxExtensions) } : [],
                .. receives ? new[] { ("receives", "Azure Service Bus", SubscriptionPackage, SubscriptionExtensions) } : [],
            ],
            EventTransportKind.Unknown => [],
            _ => [],
        };

    /// <summary>The events a type lists: its <c>[Sends&lt;T&gt;]</c> and <c>[Receives&lt;T&gt;]</c> attributes, in the order they are written.</summary>
    public static IEnumerable<AttributeData> Listings(ITypeSymbol type) =>
        type.GetAttributes().Where(a => a.AttributeClass is { IsGenericType: true } c && ( c.Is(SendsAttribute) || c.Is(ReceivesAttribute) ));

    /// <summary>Whether a listing is a <c>[Receives&lt;T&gt;]</c>.</summary>
    public static bool IsReceived(AttributeData listing) => listing.AttributeClass.Is(ReceivesAttribute);

    /// <summary>The <c>[EventHost]</c> of a type, or null when it isn't an event host.</summary>
    public static AttributeData? EventHost(ITypeSymbol type) => type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(EventHostAttribute));
}
