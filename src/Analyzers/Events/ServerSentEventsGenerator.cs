using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Generates the two methods of every event host over server-sent events: <c>Add{Host}()</c>, which registers what pushes each listed event
///     to the host's clients, and <c>Map{Host}()</c>, which maps the endpoint they connect to.
/// </summary>
/// <remarks>
///     Every generic type is closed here, so nothing is found by reflection and it all works under native AOT. The runtime half is
///     Rocket.Surgery.LaunchPad.ServerSentEvents.
/// </remarks>
[Generator]
public sealed class ServerSentEventsGenerator : IIncrementalGenerator
{
    private const string ServiceCollection = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";
    private const string EndpointBuilder = "global::Microsoft.AspNetCore.Builder.IEndpointConventionBuilder";
    private const string Authorization = "global::Microsoft.AspNetCore.Builder.AuthorizationEndpointConventionBuilderExtensions";
    private const string Endpoints = "global::Microsoft.AspNetCore.Builder.RoutingEndpointConventionBuilderExtensions";
    private const string Events = "global::" + EventNames.Namespace;

    // The host's clients, a type of its own so that each host has its own singleton. It is written into the application's own class, so its
    // name is not one the class itself or a member of it would have.
    private const string Clients = "__Clients";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hosts = EventHostPipeline.Hosts(context)
                                     .Select(static (hosts, _) => hosts.Where(host => host.Transport == EventTransportKind.ServerSentEvents).ToEquatableArray())
                                     .WithTrackingName("ServerSentEventHosts");
        context.RegisterSourceOutput(hosts, static (output, models) => Emit(output, models));
        context.RegisterSourceOutput(hosts.Combine(JsonMetadataCoverage.Provider(context, hosts)), static (output, pair) => JsonMetadataCoverage.Report(output, pair.Left, pair.Right));
    }

    private static void Emit(SourceProductionContext output, EquatableArray<EventHostModel> hosts)
    {
        var routes = new Dictionary<string, EventHostModel>(StringComparer.OrdinalIgnoreCase);
        var hintNames = new HintNames();
        foreach (var host in hosts)
        {
            output.AddSource(hintNames.Add(host.FullyQualifiedName, ".ServerSentEvents.g.cs"), Write(host));
            if (routes.TryGetValue(host.Route, out var other))
            {
                output.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.DuplicateRoute, host.Location?.ToLocation() ?? Location.None, other.Name, host.Name, host.Route));
            }
            else
            {
                routes.Add(host.Route, host);
            }
        }
    }

    private static string Write(EventHostModel host)
    {
        var members = new List<CodeMember>
        {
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
            Method(
                    Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                    Type(EndpointBuilder),
                    $"Map{host.Name}",
                    Parameters(This(Type("global::Microsoft.AspNetCore.Routing.IEndpointRouteBuilder"), "endpoints")),
                    Mapping(host)
                )
               .Documented(
                    $"<summary>\n    Maps <c>GET {Xml(host.Route)}</c>, where a client connects to receive the events of <see cref=\"{host.Identifier}\" /> as server-sent events.\n</summary>\n<returns>The endpoint, to add metadata or conventions to it.</returns>"
                ),
            Class(
                    Clients,
                    Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.SealedKeyword),
                    [BaseConstructor(Clients, Parameters(Parameter(Type("global::System.IServiceProvider"), "services")), Id("services"))],
                    Type("global::" + EventNames.ServerSentEventsClients)
                )
               .Summary($"The clients connected to <see cref=\"{host.Identifier}\" />."),
            EventHostDescriptionEmit.Member(host, Description(host)),
            PartialHook("ConfigureEndpoint", true, Parameter(Type(EndpointBuilder), "endpoint"))
               .Summary($"Customises the generated endpoint, for example with CORS or a rate limit. Implement it in your part of <see cref=\"{host.Identifier}\" />."),
        };
        var type = Class(host.Identifier, Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword, SyntaxKind.PartialKeyword), members)
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Events.ServerSentEvents", typeof(ServerSentEventsGenerator).Assembly.GetName().Version));
        // MapGet is called as an extension: HotChocolate.AspNetCore declares a class with the same full name as ASP.NET Core's.
        return Render(host.Namespace, [type], ["Microsoft.AspNetCore.Builder"]).AllowObsolete(host.Events.Any(e => e.IsObsolete));
    }

    // What a client that reads the AsyncAPI document has to know: how to ask for the stream, and which of its events is which.
    private static EventHostDescription Description(EventHostModel host) =>
        new(
            "sse",
            // An event's name on the wire needs no escaping in JSON (EventHostReader).
            static listing => new() { MessageBindings = $$$"""{"x-sse":{"event":"{{{listing.Name}}}"}}""" }
        )
        {
            Route = host.Route,
            AddressBindings = """{"x-sse":{"method":"GET","contentType":"text/event-stream"}}""",
        };

    // One pusher for each event. TryAddEnumerable tells them apart by the type each factory returns, which takes in the host's clients and the
    // event, so the hosts that list one event each have theirs and a second call adds nothing.
    private static IEnumerable<CodeStatement> Registrations(EventHostModel host)
    {
        var services = Id("services");
        yield return ThrowIfNull("services");
        yield return Statement(Invoke(Member($"{Events}.EventServiceCollectionExtensions", "AddLaunchPadEvents"), services));
        yield return EventHostDescriptionEmit.Register(services);
        yield return Statement(Invoke(GenericMember(Name(ServiceCollectionDescriptors), "TryAddSingleton", Type(Clients)), services));
        foreach (var listing in host.Events)
        {
            var service = Generic($"{Events}.IEventPusher", Type(listing.Type));
            var pusher = Generic($"global::{EventNames.ServerSentEventsNamespace}.ServerSentEventsPusher", Type(Clients), Type(listing.Type));
            yield return Statement(
                Invoke(
                    Member(ServiceCollectionDescriptors, "TryAddEnumerable"),
                    services,
                    Invoke(
                        GenericMember(Name("global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor"), "Singleton", service, pusher),
                        StaticLambda("provider", New(pusher, GetRequiredService(Type(Clients), Id("provider")), Literal(listing.Name)))
                    )
                )
            );
        }

        yield return Return(services);
    }

    private static IEnumerable<CodeStatement> Mapping(EventHostModel host)
    {
        var endpoint = Id("endpoint");
        CodeStatement Configure(string type, string method, params CodeExpression[] arguments) => Statement(Invoke(Member(type, method), [endpoint, .. arguments]));

        yield return ThrowIfNull("endpoints");
        yield return Var("clients", GetRequiredService(Type(Clients), Member(Id("endpoints"), "ServiceProvider")));
        // A RequestDelegate, not a handler: ASP.NET Core would read a handler's parameters by reflection.
        yield return Var(
            "endpoint",
            Invoke(Member(Id("endpoints"), "MapGet"), Literal(host.Route), New(Type("global::Microsoft.AspNetCore.Http.RequestDelegate"), Member(Id("clients"), "ConnectAsync")))
        );
        yield return Configure(Endpoints, "WithDisplayName", Literal($"{host.Name} (server-sent events)"));
        yield return Configure(Endpoints, "WithMetadata", Id(EventHostDescriptionEmit.Field));
        // OpenAPI describes operations; a stream of events is neither one nor over in time. The AsyncAPI documents describe it.
        yield return Configure("global::Microsoft.AspNetCore.Http.OpenApiRouteHandlerBuilderExtensions", "ExcludeFromDescription");
        yield return Configure("global::Microsoft.AspNetCore.Builder.RequestTimeoutsIEndpointConventionBuilderExtensions", "DisableRequestTimeout");
        // A client that is not signed in is answered 401, not sent to a login page it can't read events from.
        yield return Configure("global::Microsoft.AspNetCore.Builder.CookieRedirectEndpointConventionBuilderExtensions", "DisableCookieRedirect");
        foreach (var statement in Authorize(host)) yield return statement;
        yield return Statement(Invoke(Id("ConfigureEndpoint"), endpoint));
        yield return Return(endpoint);
    }

    // Every policy has to pass. A host that says nothing about who may connect is for authenticated users, rather than open.
    private static IEnumerable<CodeStatement> Authorize(EventHostModel host)
    {
        static CodeStatement Call(string method, params CodeExpression[] arguments) => Statement(Invoke(Member(Authorization, method), [Id("endpoint"), .. arguments]));

        if (host.AllowAnonymous)
        {
            yield return Call("AllowAnonymous");
            yield break;
        }

        foreach (var policy in host.Policies) yield return Call("RequireAuthorization", Literal(policy));
        if (host.Roles.Any() || host.AuthenticationSchemes.Any())
        {
            var settings = new List<(string, CodeExpression)>();
            if (host.Roles.Any()) settings.Add(("Roles", Literal(string.Join(",", host.Roles))));
            if (host.AuthenticationSchemes.Any()) settings.Add(("AuthenticationSchemes", Literal(string.Join(",", host.AuthenticationSchemes))));
            yield return Call("RequireAuthorization", New(Type("global::Microsoft.AspNetCore.Authorization.AuthorizeAttribute"), [], settings));
        }
        else if (!host.Policies.Any())
        {
            yield return Call("RequireAuthorization");
        }
    }
}
