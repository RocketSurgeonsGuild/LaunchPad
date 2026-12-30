using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>The names of what an event host and its events are made of, which every area has to know events by.</summary>
internal static class EventNames
{
    public const string Namespace = "Rocket.Surgery.LaunchPad.Events";
    public const string EventAttribute = Namespace + ".EventAttribute";
    public const string EventHostAttribute = Namespace + ".EventHostAttribute";
    public const string SendsAttribute = Namespace + ".SendsAttribute`1";
    public const string ReceivesAttribute = Namespace + ".ReceivesAttribute`1";

    /// <summary>The package an event host that receives events needs, and the request an application derives from for each.</summary>
    public const string ReceivingPackage = "Rocket.Surgery.LaunchPad.Foundation.Events.Receiving";

    public const string Received = Namespace + ".Received`1";
    public const string ReceivedEvent = Namespace + ".IReceivedEvent";

    /// <summary>The union a handler of a received event answers, and what makes the rejection of an invalid event.</summary>
    public const string Outcome = Namespace + ".Outcome";

    public const string ReceivedEventRejection = Namespace + ".ReceivedEventRejection";

    /// <summary>The package an event host over server-sent events needs, and the type that says it is referenced.</summary>
    public const string ServerSentEventsPackage = "Rocket.Surgery.LaunchPad.ServerSentEvents";

    public const string ServerSentEventsNamespace = "Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents";
    public const string ServerSentEventsClients = ServerSentEventsNamespace + ".ServerSentEventsClients";

    /// <summary>The package an event host over SignalR needs, and the type that says it is referenced.</summary>
    public const string SignalRPackage = "Rocket.Surgery.LaunchPad.SignalR";

    public const string SignalRNamespace = "Rocket.Surgery.LaunchPad.AspNetCore.SignalR";
    public const string SignalREventHost = SignalRNamespace + ".SignalREventHost";

    /// <summary>The packages an event host over Azure Service Bus needs, the second to send events, and the types that say they are referenced.</summary>
    public const string AzureServiceBusPackage = "Rocket.Surgery.LaunchPad.AzureServiceBus";

    public const string AzureServiceBusOptions = AzureServiceBusPackage + ".AzureServiceBusOptions";
    public const string OutboxPackage = "Rocket.Surgery.LaunchPad.EntityFramework.Events";
    public const string OutboxExtensions = OutboxPackage + ".OutboxServiceCollectionExtensions";
    public const string InboxExtensions = OutboxPackage + ".InboxServiceCollectionExtensions";

    /// <summary>The events a type lists: its <c>[Sends&lt;T&gt;]</c> and <c>[Receives&lt;T&gt;]</c> attributes, in the order they are written.</summary>
    public static IEnumerable<AttributeData> Listings(ITypeSymbol type) =>
        type.GetAttributes().Where(a => a.AttributeClass is { IsGenericType: true } c && ( c.Is(SendsAttribute) || c.Is(ReceivesAttribute) ));

    /// <summary>Whether a listing is a <c>[Receives&lt;T&gt;]</c>.</summary>
    public static bool IsReceived(AttributeData listing) => listing.AttributeClass.Is(ReceivesAttribute);

    /// <summary>The <c>[EventHost]</c> of a type, or null when it isn't an event host.</summary>
    public static AttributeData? EventHost(ITypeSymbol type) => type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(EventHostAttribute));
}
