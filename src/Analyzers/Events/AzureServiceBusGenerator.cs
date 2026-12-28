using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Generates <c>Add{Host}()</c> of every event host over Azure Service Bus, which registers the topic of each listed event and the outbox
///     that keeps the event until it is sent.
/// </summary>
/// <remarks>
///     This is the only place that knows both: Rocket.Surgery.LaunchPad.AzureServiceBus sends and references no database, and
///     Rocket.Surgery.LaunchPad.EntityFramework.Events keeps events for any broker.
/// </remarks>
[Generator]
public sealed class AzureServiceBusGenerator : IIncrementalGenerator
{
    private const string ServiceCollection = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";

    // The namespace is the deployment's, so the documents have a variable for it.
    private const string Server = "{namespace}.servicebus.windows.net";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hosts = EventHostPipeline.Hosts(context)
                                     .Select(static (hosts, _) => hosts.Where(host => host.Transport == EventTransportKind.AzureServiceBus).ToEquatableArray())
                                     .WithTrackingName("AzureServiceBusHosts");
        context.RegisterSourceOutput(hosts, static (output, models) => Emit(output, models));
        context.RegisterSourceOutput(hosts.Combine(JsonMetadataCoverage.Provider(context, hosts)), static (output, pair) => JsonMetadataCoverage.Report(output, pair.Left, pair.Right));
    }

    private static void Emit(SourceProductionContext output, EquatableArray<EventHostModel> hosts)
    {
        var topics = new Dictionary<string, (EventHostModel Host, EventListingModel Listing)>(StringComparer.OrdinalIgnoreCase);
        var hintNames = new HintNames();
        foreach (var host in hosts)
        {
            output.AddSource(hintNames.Add(host.FullyQualifiedName, ".AzureServiceBus.g.cs"), Write(host));
            foreach (var listing in host.Events)
            {
                if (topics.TryGetValue(listing.Name, out var other))
                {
                    output.ReportDiagnostic(
                        Diagnostic.Create(
                            EventDiagnostics.DuplicateTopic,
                            listing.Location?.ToLocation() ?? Location.None,
                            Display(other.Listing),
                            other.Host.Name,
                            Display(listing),
                            host.Name,
                            listing.Name
                        )
                    );
                }
                else
                {
                    topics.Add(listing.Name, (host, listing));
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
                $"<summary>\n    Registers what keeps a published event of <see cref=\"{host.Identifier}\" /> with the changes of <see cref=\"{Xml(host.DbContext!)}\" />, and sends it to\n    its Azure Service Bus topic once they are committed. Calling it again changes nothing.\n</summary>\n<returns>The services.</returns>"
            );
        var type = Class(
                host.Identifier,
                Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword, SyntaxKind.PartialKeyword),
                [add, EventHostDescriptionEmit.Member(host, Description)]
            )
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Events.AzureServiceBus", typeof(AzureServiceBusGenerator).Assembly.GetName().Version));
        return Render(host.Namespace, [type]).AllowObsolete(host.Events.Any(e => e.IsObsolete));
    }

    // What a service that reads the AsyncAPI document has to know: which topic to subscribe to, and what a message has beside the event. A
    // topic's channel and message are the same for every host that names it, whichever way the event goes; what is only about sending or
    // receiving it, such as a subscription, goes in the listing's Bindings.
    private static EventHostDescription Description { get; } = new(
        "amqp",
        // An event's name on the wire needs no escaping in JSON (EventHostReader).
        static listing => new()
        {
            Address = listing.Name,
            AddressBindings = """{"x-servicebus":{"type":"topic"}}""",
            MessageBindings = $$$"""{"x-servicebus":{"subject":"{{{listing.Name}}}"}}""",
            Headers = Properties(listing.Name),
        }
    )
    { Server = Server };

    // The application properties EventMessage puts on a message (Rocket.Surgery.LaunchPad.AzureServiceBus). An event published outside of any
    // trace may have none of the last five.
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
        yield return Statement(Invoke(Member($"global::{EventNames.Namespace}.EventServiceCollectionExtensions", "AddLaunchPadEvents"), services));
        yield return EventHostDescriptionEmit.Register(services);
        foreach (var listing in host.Events)
        {
            yield return Statement(
                Invoke(
                    Member($"global::{EventNames.AzureServiceBusPackage}.AzureServiceBusServiceCollectionExtensions", "AddAzureServiceBusTopic"),
                    services,
                    Literal(listing.Name)
                )
            );
            yield return Statement(
                Invoke(
                    GenericMember(Name($"global::{EventNames.OutboxPackage}.OutboxServiceCollectionExtensions"), "AddOutboxEvent", Type(host.DbContext!), Type(listing.Type)),
                    services,
                    Literal(name),
                    Literal(listing.Name),
                    StaticLambda(
                        "provider",
                        Invoke(Member($"global::{EventNames.AzureServiceBusPackage}.AzureServiceBusEventSender", "Create"), Id("provider"), Literal(listing.Name))
                    )
                )
            );
        }

        yield return Return(services);
    }
}
