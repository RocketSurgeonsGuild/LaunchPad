using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>What carries the events of an event host, as <c>EventTransport</c> says on <c>[EventHost]</c>.</summary>
internal enum EventTransportKind
{
    Unknown,
    ServerSentEvents,
    SignalR,
    AzureServiceBus,
}

/// <summary>The names of what an event host and its events are made of, which every area has to know events by.</summary>
internal static class EventNames
{
    public const string Namespace = "Rocket.Surgery.LaunchPad.Events";
    public const string EventAttribute = Namespace + ".EventAttribute";

    /// <summary>What a published event implements, and what names a closed generic one.</summary>
    public const string Event = Namespace + ".IEvent";

    public const string EventTypeNames = Namespace + ".EventTypeNames";
    public const string EventHostAttribute = Namespace + ".EventHostAttribute";
    public const string SendsAttribute = Namespace + ".SendsAttribute`1";
    public const string ReceivesAttribute = Namespace + ".ReceivesAttribute`1";

    /// <summary>The request an application derives from for each event it receives.</summary>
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

    public const string TopicPackage = "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus";
    public const string TopicNamespace = "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus";
    public const string SenderExtensions = TopicNamespace + ".SenderServiceCollectionExtensions";
    public const string SubscriptionPackage = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus";
    public const string SubscriptionNamespace = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus";
    public const string SubscriptionExtensions = SubscriptionNamespace + ".SubscriptionServiceCollectionExtensions";
    public const string OutboxPackage = "Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework";
    public const string OutboxNamespace = "Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework";
    public const string OutboxExtensions = OutboxNamespace + ".OutboxServiceCollectionExtensions";
    public const string InboxPackage = "Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework";
    public const string InboxNamespace = "Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework";
    public const string InboxExtensions = InboxNamespace + ".InboxServiceCollectionExtensions";
    public static readonly string[] StoreAssemblies = [OutboxPackage, InboxPackage];

    /// <summary>The events a type lists: its <c>[Sends&lt;T&gt;]</c> and <c>[Receives&lt;T&gt;]</c> attributes, in the order they are written.</summary>
    public static IEnumerable<AttributeData> Listings(ITypeSymbol type) =>
        type.GetAttributes().Where(a => a.AttributeClass is { IsGenericType: true } c && ( c.Is(SendsAttribute) || c.Is(ReceivesAttribute) ));

    /// <summary>Whether a listing is a <c>[Receives&lt;T&gt;]</c>.</summary>
    public static bool IsReceived(AttributeData listing) => listing.AttributeClass.Is(ReceivesAttribute);

    /// <summary>The <c>[EventHost]</c> of a type, or null when it isn't an event host.</summary>
    public static AttributeData? EventHost(ITypeSymbol type) => type.MayHave("EventHost") ? type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(EventHostAttribute)) : null;

    /// <summary>What carries the events of a host.</summary>
    public static EventTransportKind TransportOf(INamedTypeSymbol host) =>
        EventHost(host) is { ConstructorArguments: [{ Value: int value }] } ? Transport(value) : EventTransportKind.Unknown;

    /// <summary>The values of <c>EventTransport</c> in the host attribute.</summary>
    public static EventTransportKind Transport(int value) =>
        value switch
        {
            0 => EventTransportKind.ServerSentEvents,
            1 => EventTransportKind.SignalR,
            2 => EventTransportKind.AzureServiceBus,
            _ => EventTransportKind.Unknown,
        };

    /// <summary>Whether clients connect to an endpoint of the host, whose access rules are asked there.</summary>
    public static bool HasEndpoint(EventTransportKind transport) => transport is EventTransportKind.ServerSentEvents or EventTransportKind.SignalR;
}
