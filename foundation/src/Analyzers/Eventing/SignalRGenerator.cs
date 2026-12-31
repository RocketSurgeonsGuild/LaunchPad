using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Json;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>
///     Generates the hub of every event host over SignalR and its two methods: <c>Add{Host}()</c>, which registers what calls the clients'
///     method for each listed event, and <c>Map{Host}()</c>, which maps the hub.
/// </summary>
/// <remarks>
///     The hub has no methods, so a client can't call the server over it, and it is not a <c>Hub&lt;T&gt;</c>, which native AOT doesn't
///     support: the methods of the clients are called by name. The runtime half is Rocket.Surgery.LaunchPad.Events.Producers.SignalR.
/// </remarks>
[Generator]
public sealed class SignalRGenerator : IIncrementalGenerator
{
    private const string ServiceCollection = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";
    private const string EndpointBuilder = "global::Microsoft.AspNetCore.Builder.IEndpointConventionBuilder";
    private const string ConnectionOptions = "global::Microsoft.AspNetCore.Http.Connections.HttpConnectionDispatcherOptions";
    private const string Runtime = "global::" + EventNames.SignalREventHost;
    private const string Events = "global::" + EventNames.Namespace;

    // A type of its own for each host. It is written into the application's own class, so its name is not one the class itself or a member of
    // it would have.
    private const string Hub = "__Hub";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var all = EventHostPipeline.Readings(context);
        var readings = all.Select(static (hosts, _) => hosts.Where(reading => reading.Host.Transport == EventTransportKind.SignalR).ToEquatableArray());
        var hosts = EventHostPipeline.Hosts(readings, EventTransportKind.SignalR).WithTrackingName("SignalRHosts");
        context.RegisterSourceOutput(hosts, static (output, models) => Emit(output, models));
        context.RegisterSourceOutput(readings.Combine(JsonMetadataCoverage.Provider(context, hosts)), static (output, pair) => JsonMetadataCoverage.Report(output, pair.Right, pair.Left.SelectMany(reading => reading.JsonTypes)));
        context.RegisterSourceOutput(all, static (output, models) => ReportDuplicateRoutes(output, models));
    }

    private static void Emit(SourceProductionContext output, EquatableArray<EventHostModel> hosts)
    {
        foreach (var host in hosts) output.AddSource(HintNames.Of(host.FullyQualifiedName, "SignalR"), Write(host));
    }

    // Of two hosts of which one at least is over SignalR; ServerSentEventsGenerator reports two that are both over server-sent events.
    private static void ReportDuplicateRoutes(SourceProductionContext output, EquatableArray<EventHostReading> hosts)
    {
        var routes = new Dictionary<string, EventHostModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var (host, location, _) in hosts.Where(reading => reading.Host.Transport is EventTransportKind.SignalR or EventTransportKind.ServerSentEvents))
        {
            if (!routes.TryGetValue(host.Route, out var other))
            {
                routes.Add(host.Route, host);
            }
            else if (host.Transport == EventTransportKind.SignalR || other.Transport == EventTransportKind.SignalR)
            {
                output.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.DuplicateRoute, location.ToLocation(), other.Name, host.Name, host.Route));
            }
        }
    }

    private static string Write(EventHostModel host)
    {
        // Without what would ask the host's rules there is no endpoint to open (LPAD6010).
        CodeMember[] map = !host.HasEndpoint ? [] :
        [
            Method(
                    Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                    Type(EndpointBuilder),
                    $"Map{host.Name}",
                    Parameters(This(Type("global::Microsoft.AspNetCore.Routing.IEndpointRouteBuilder"), "endpoints")),
                    Mapping(host)
                )
               .Documented(
                    $"<summary>\n    Maps the SignalR hub <c>{Xml(host.Route)}</c>, which calls a client's method named after each event of <see cref=\"{host.Identifier}\" />.\n</summary>\n<returns>The endpoints of the hub, to add metadata or conventions to them.</returns>"
                ),
        ];
        List<CodeMember> members =
        [
            Method(
                    Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                    Type(ServiceCollection),
                    $"Add{host.Name}",
                    Parameters(This(Type(ServiceCollection), "services")),
                    Registrations(host)
                )
               .Documented(
                    $"<summary>\n    Registers what sends a published event to the clients of <see cref=\"{host.Identifier}\" />. Calling it again changes nothing.\n</summary>\n<returns>The services.</returns>"
                ),
            .. map,
            Class(Hub, Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.SealedKeyword), [], Type("global::Microsoft.AspNetCore.SignalR.Hub"))
               .Summary($"The hub of <see cref=\"{host.Identifier}\" />. It has no methods, so a client can't call the server."),
            EventHostDescriptionEmit.Member(host, Description(host)),
            PartialHook("ConfigureEndpoint", true, Parameter(Type(EndpointBuilder), "endpoint"))
               .Summary($"Customises the hub's endpoints, for example with CORS or a rate limit. Implement it in your part of <see cref=\"{host.Identifier}\" />."),
            PartialHook("ConfigureConnections", true, Parameter(Type(ConnectionOptions), "options"))
               .Summary($"Customises the hub's connections, for example their transports or whether they end with the client's token. Implement it in your part of <see cref=\"{host.Identifier}\" />."),
        ];
        var type = Class(host.Identifier, Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword, SyntaxKind.PartialKeyword), members)
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Events.SignalR", typeof(SignalRGenerator).Assembly.GetName().Version));
        return Render(host.Namespace, [type]).AllowObsolete(host.Events.Any(e => e.IsObsolete));
    }

    // What a client that reads the AsyncAPI document has to know: the protocols it can speak, which only the running application knows, the method
    // each event calls, and its two arguments. The first is the payload; the second, EventAttributes of the runtime half, is what the document
    // calls headers.
    private static EventHostDescription Description(EventHostModel host) =>
        new(
            "wss",
            // An event's name on the wire needs no escaping in JSON (EventHostReader).
            static (_, listing) => new()
            {
                MessageBindings = $$$"""{"x-signalr":{"method":"{{{listing.Name}}}","arguments":["payload","headers"]}}""",
                Headers = $$$"""{"type":"object","properties":{"id":{"type":"string","description":"The ID of the publish, the same on every event host."},"type":{"type":"string","const":"{{{listing.Name}}}"},"time":{"type":"string","format":"date-time","description":"When the event was published."},"traceparent":{"type":"string","description":"The trace the event was published in, if there was one."}},"required":["id","type","time"]}""",
            }
        )
        {
            Route = host.Route,
            AddressBindingsFactory = Member(Runtime, "AddressBindings"),
        };

    // One pusher for each event. TryAddEnumerable tells them apart by the type each factory returns, which takes in the host's hub and the
    // event, so the hosts that list one event each have theirs and a second call adds nothing.
    private static IEnumerable<CodeStatement> Registrations(EventHostModel host)
    {
        var services = Id("services");
        yield return ThrowIfNull("services");
        yield return Statement(Invoke(Member($"{Events}.EventPublisherServiceCollectionExtensions", "AddLaunchPadEvents"), services));
        yield return EventHostDescriptionEmit.Register(services);
        yield return Statement(Invoke(GenericMember(Name(Runtime), "AddHub", Type(Hub)), services));
        foreach (var listing in host.Events)
        {
            var service = Generic($"{Events}.IEventPusher", Type(listing.Type));
            var pusher = Generic($"global::{EventNames.SignalRNamespace}.SignalRPusher", Type(Hub), Type(listing.Type));
            yield return Statement(
                Invoke(
                    Member(ServiceCollectionDescriptors, "TryAddEnumerable"),
                    services,
                    Invoke(
                        GenericMember(Name("global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor"), "Singleton", service, pusher),
                        StaticLambda("provider", New(pusher, Id("provider"), Literal(listing.Name)))
                    )
                )
            );
        }

        yield return Return(services);
    }

    private static IEnumerable<CodeStatement> Mapping(EventHostModel host)
    {
        yield return ThrowIfNull("endpoints");
        yield return Var(
            "endpoint",
            Invoke(
                GenericMember(Name(Runtime), "MapHub", Type(Hub)),
                Id("endpoints"),
                Literal(host.Route),
                Id(EventHostDescriptionEmit.Field),
                // Not a method group: a partial method nobody implements has none. A host for everyone lets a client in again without a sign-in, so
                // it doesn't matter there whether it has expired.
                host.AllowAnonymous
                    ? StaticLambda("options", Block(Statement(Assign(Member(Id("options"), "CloseOnAuthenticationExpiration"), False)), Statement(ConfigureConnections())))
                    : StaticLambda("options", ConfigureConnections())
            )
        );
        foreach (var statement in EventHostEndpoint.Authorize(host)) yield return statement;
        yield return Statement(Invoke(Id("ConfigureEndpoint"), Id("endpoint")));
        yield return Return(Id("endpoint"));

        static CodeExpression ConfigureConnections() => Invoke(Id("ConfigureConnections"), Id("options"));
    }
}
