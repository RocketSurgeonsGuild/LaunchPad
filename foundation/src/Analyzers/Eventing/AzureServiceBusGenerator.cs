using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Json;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>
///     Generates <c>Add{Host}()</c> of every event host over Azure Service Bus, which registers the topic of each event it sends and the outbox
///     that keeps the event until it is sent, and the subscription of each event it receives, the inbox that has it handled once and the request
///     that hands it to its handler.
/// </summary>
/// <remarks>
///     This is the only place that knows them all: Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus sends and
///     Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus receives, and neither references a database.
///     Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework keeps events for any broker,
///     Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework records those from any, and Rocket.Surgery.LaunchPad.Events.Consumers, which
///     both packages that receive bring, sends an event of any broker through Keryx.
/// </remarks>
[Generator]
public sealed class AzureServiceBusGenerator : IIncrementalGenerator
{
    private const string ServiceCollection = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";

    // The namespace is the deployment's, so the documents have a variable for it.
    private const string Server = "{namespace}.servicebus.windows.net";

    // What Received<T> says about its message, which IncomingEvent has under the same names.
    private static readonly string[] MessageProperties = ["Id", "Source", "Time", "DeliveryCount"];

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = EventHostPipeline.Readings(context).Select(static (hosts, _) => hosts.Where(reading => reading.Host.Transport == EventTransportKind.AzureServiceBus).ToEquatableArray());
        var hosts = EventHostPipeline.Hosts(readings, EventTransportKind.AzureServiceBus).WithTrackingName("AzureServiceBusHosts");
        context.RegisterSourceOutput(hosts, static (output, models) => Emit(output, models));
        context.RegisterSourceOutput(readings, static (output, models) => ReportDuplicateTopics(output, models));
        context.RegisterSourceOutput(readings.Combine(JsonMetadataCoverage.Provider(context, hosts)), static (output, pair) => JsonMetadataCoverage.Report(output, pair.Right, pair.Left.SelectMany(reading => reading.JsonTypes)));
    }

    private static void Emit(SourceProductionContext output, EquatableArray<EventHostModel> hosts)
    {
        foreach (var host in hosts) output.AddSource(HintNames.Of(host.FullyQualifiedName, "AzureServiceBus"), Write(host));
    }

    private static void ReportDuplicateTopics(SourceProductionContext output, EquatableArray<EventHostReading> hosts)
    {
        var topics = new Dictionary<string, List<(EventHostModel Host, EventListingModel Listing)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var reading in hosts)
        {
            var host = reading.Host;
            foreach (var (listing, location) in reading.Events)
            {
                if (!topics.TryGetValue(listing.Name, out var others)) topics.Add(listing.Name, others = []);
                // An application can receive what it sends, so an event has its topic once each way.
                if (others.FirstOrDefault(o => o.Listing.Type != listing.Type || o.Listing.IsReceived == listing.IsReceived) is { Host: { } } other)
                {
                    output.ReportDiagnostic(
                        Diagnostic.Create(
                            EventDiagnostics.DuplicateTopic,
                            location.ToLocation(),
                            Display(other.Listing),
                            other.Host.Name,
                            Display(listing),
                            host.Name,
                            (other.Listing.IsReceived, listing.IsReceived) switch { (true, true) => "received from", (false, false) => "sent to", _ => "on" },
                            listing.Name
                        )
                    );
                }
                else
                {
                    others.Add((host, listing));
                }
            }
        }
    }

    private static string Display(EventListingModel listing) => listing.Type.Replace("global::", "");

    private static string Write(EventHostModel host)
    {
        var add = Method(
                Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                Type(ServiceCollection),
                $"Add{host.Name}",
                Parameters(This(Type(ServiceCollection), "services")),
                Registrations(host)
            )
           .Documented(
                $"<summary>\n    {Summary(host)}Calling it again changes nothing.\n</summary>\n<returns>The services.</returns>"
            );
        var type = Class(
                host.Identifier,
                Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword, SyntaxKind.PartialKeyword),
                [add, EventHostDescriptionEmit.Member(host, Description)]
            )
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Events.AzureServiceBus", typeof(AzureServiceBusGenerator).Assembly.GetName().Version));
        return Render(host.Namespace, [type]).AllowObsolete(host.Events.Any(e => e.IsObsolete));
    }

    private static string Summary(EventHostModel host) =>
        ( host.DbContext is { } context && host.Events.Any(listing => !listing.IsReceived)
            ? $"Registers what keeps a published event of <see cref=\"{host.Identifier}\" /> with the changes of <see cref=\"{Xml(context)}\" />, and sends it to\n    its Azure Service Bus topic once they are committed. "
            : "" )
      + ( host.Subscription is { } subscription
            ? $"Registers what receives the events of <see cref=\"{host.Identifier}\" /> from the subscription <c>{Xml(subscription)}</c> of their Azure\n    Service Bus topics, and hands each to its handler{( host.HasInbox ? $", once: the inbox of\n    <see cref=\"{Xml(host.DbContext!)}\" /> skips one it was handed before" : "" )}. "
            : "" );

    // What a service that reads the AsyncAPI document has to know: which topic to subscribe to, and what a message has beside the event. A
    // topic's channel and message are the same for every host that names it, whichever way the event goes; what is only about sending or
    // receiving it, such as a subscription, goes in the listing's Bindings.
    private static EventHostDescription Description { get; } = new(
        "amqp",
        // An event's name on the wire needs no escaping in JSON (EventHostReader).
        static (host, listing) => new()
        {
            Receives = listing.IsReceived,
            // Nor does the name of a subscription.
            Bindings = listing.IsReceived ? $$$"""{"x-servicebus":{"subscription":"{{{host.Subscription}}}"}}""" : null,
            Address = listing.Name,
            AddressBindings = """{"x-servicebus":{"type":"topic"}}""",
            MessageBindings = $$$"""{"x-servicebus":{"subject":"{{{listing.Name}}}"}}""",
            Headers = Properties(listing.Name),
        }
    )
    { Server = Server };

    // The application properties EventMessage puts on a message (Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus). An event published
    // outside of any trace may have none of the last five.
    private static string Properties(string name) =>
        $$"""
        {"type":"object","properties":{
        "cloudEvents_specversion":{"type":"string","const":"1.0"},
        "cloudEvents_id":{"type":"string","description":"The ID of the publish, the same however often the event is sent. It is the MessageId too."},
        "cloudEvents_type":{"type":"string","const":"{{name}}"},
        "cloudEvents_source":{"type":"string","format":"uri-reference","description":"The application that published the event."},
        "cloudEvents_time":{"type":"string","format":"date-time","description":"When the event was published, as an AMQP timestamp."},
        "cloudEvents_traceparent":{"type":"string","description":"The trace the event was published in, as W3C trace context."},
        "cloudEvents_tracestate":{"type":"string","description":"The vendors' part of the trace, where there is one."},
        "traceparent":{"type":"string","description":"The same as cloudEvents_traceparent."},
        "tracestate":{"type":"string","description":"The same as cloudEvents_tracestate."},
        "Diagnostic-Id":{"type":"string","description":"The same as cloudEvents_traceparent, under the name the Azure SDKs read."}
        },"required":["cloudEvents_specversion","cloudEvents_id","cloudEvents_type","cloudEvents_source","cloudEvents_time"]}
        """.Replace("\r", "").Replace("\n", "");

    private static IEnumerable<CodeStatement> Registrations(EventHostModel host)
    {
        var services = Id("services");
        var name = host.Namespace is null ? host.Name : $"{host.Namespace}.{host.Name}";
        yield return ThrowIfNull("services");
        // The publisher is in the package of what sends, which a host that only receives doesn't need.
        if (host.Events.Any(listing => !listing.IsReceived))
        {
            yield return Statement(Invoke(Member($"global::{EventNames.Namespace}.EventPublisherServiceCollectionExtensions", "AddLaunchPadEvents"), services));
        }

        yield return EventHostDescriptionEmit.Register(services);
        foreach (var listing in host.Events)
        {
            if (listing.Request is { } request)
            {
                foreach (var registration in Receiving(host, listing, request, name)) yield return registration;
                continue;
            }

            yield return Statement(
                Invoke(
                    Member($"global::{EventNames.TopicExtensions}", "AddAzureServiceBusTopic"),
                    services,
                    Literal(listing.Name)
                )
            );
            yield return Statement(
                Invoke(
                    GenericMember(Name($"global::{EventNames.OutboxExtensions}"), "AddOutboxEvent", Type(host.DbContext!), Type(listing.Type)),
                    services,
                    Literal(name),
                    Literal(listing.Name),
                    StaticLambda(
                        "provider",
                        Invoke(Member($"global::{EventNames.TopicNamespace}.AzureServiceBusEventSender", "Create"), Id("provider"), Literal(listing.Name))
                    )
                )
            );
        }

        yield return Return(services);
    }

    // The request is made by its own constructor, so nothing is found or created through reflection.
    private static IEnumerable<CodeStatement> Receiving(EventHostModel host, EventListingModel listing, string request, string name)
    {
        var services = Id("services");
        yield return Statement(
            Invoke(GenericMember(Name($"global::{EventNames.Namespace}.ReceivedEventServiceCollectionExtensions"), "AddReceivedEvent", Type(listing.Type), Type(request)), services)
        );
        if (host.HasInbox)
        {
            yield return Statement(
                Invoke(
                    GenericMember(Name($"global::{EventNames.InboxExtensions}"), "AddInboxEvent", Type(host.DbContext!), Type(request)),
                    services,
                    Literal(host.Subscription!),
                    Literal(listing.Name)
                )
            );
        }

        yield return Statement(
            Invoke(
                Member($"global::{EventNames.SubscriptionExtensions}", "AddAzureServiceBusSubscription"),
                services,
                Literal(listing.Name),
                Literal(host.Subscription!),
                Literal(name),
                StaticLambda(
                    "provider",
                    Invoke(
                        GenericMember(Name($"global::{EventNames.Namespace}.EventReceiver"), "Create", Type(listing.Type), Type(request)),
                        Id("provider"),
                        Literal(listing.Name),
                        Lambda(
                            ["received", "incoming"],
                            New(
                                Type(request),
                                [Id("received")],
                                [.. MessageProperties.Select(name => (name, Member("incoming", name))), ("Subscription", Literal(host.Subscription!))]
                            ),
                            isStatic: true
                        )
                    )
                )
            )
        );
    }
}
