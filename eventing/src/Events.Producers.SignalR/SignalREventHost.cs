using System.ComponentModel;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class SignalREventHost
{
    // The name of SignalR's JSON protocol on the wire.
    private const string JsonProtocol = "json";

    // What an event can be written as, the default first.
    private static readonly string[] Protocols = [JsonProtocol, EventMessagePackProtocol.ProtocolName];

    /// <summary>
    ///     Adds SignalR with the application's JSON contexts, and lets the clients of the hub speak JSON, and MessagePack in an application that
    ///     adds SignalR's MessagePack protocol: an event can be written as either.
    /// </summary>
    /// <typeparam name="THub">The hub of the event host.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddHub<THub>(IServiceCollection services)
        where THub : Hub
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSignalR();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<JsonHubProtocolOptions>, ApplicationJsonOptions>());
        // Not AddHubOptions, which copies the application's settings for every hub and leaves some out: what isn't set here is theirs.
        services.Configure<HubOptions<THub>>(static options => options.SupportedProtocols = [.. Protocols]);
        AddProtocolResolver(services);
        services.TryAddSingleton<HubConnections>();
        return services;
    }

    // Puts EventHubProtocolResolver over the resolver there is, once.
    private static void AddProtocolResolver(IServiceCollection services)
    {
        if (services.Any(d => d.ServiceType == typeof(EventHubProtocolResolver))) return;
        var resolver = services.Last(d => d.ServiceType == typeof(IHubProtocolResolver) && !d.IsKeyedService);
        services.AddSingleton(provider => new EventHubProtocolResolver(Create(provider)));
        services.Replace(ServiceDescriptor.Singleton<IHubProtocolResolver>(static provider => provider.GetRequiredService<EventHubProtocolResolver>()));

        IHubProtocolResolver Create(IServiceProvider provider) =>
            (IHubProtocolResolver)( resolver.ImplementationInstance ?? resolver.ImplementationFactory?.Invoke(provider) ?? ActivatorUtilities.CreateInstance(provider, resolver.ImplementationType!) );
    }

    /// <summary>
    ///     What the AsyncAPI documents say of the hub of an event host: the protocols its clients can speak. MessagePack is one only in an
    ///     application that adds it, before or after its event hosts, so the application has to be asked.
    /// </summary>
    /// <param name="services">The application's services.</param>
    /// <returns>The JSON of the document's <c>bindings</c>.</returns>
    public static string AddressBindings(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var resolver = services.GetRequiredService<IHubProtocolResolver>();
        var protocols = Protocols.Where(protocol => resolver.GetProtocol(protocol, null) is { }).Select(static protocol => $"\"{protocol}\"");
        return $$$"""{"x-signalr":{"protocols":[{{{string.Join(',', protocols)}}}]}}""";
    }

    /// <summary>
    ///     Maps the hub of an event host.
    /// </summary>
    /// <typeparam name="THub">The hub of the event host.</typeparam>
    /// <param name="endpoints">The application's endpoints.</param>
    /// <param name="route">The route of the hub.</param>
    /// <param name="host">What the host sends. Only the endpoint clients connect to carries it, not the one they negotiate with first.</param>
    /// <param name="configureConnections">
    ///     Configures the connections of the hub, after <see cref="SignalREventsOptions.CloseOnAuthenticationExpiration" /> did.
    /// </param>
    /// <returns>The endpoints of the hub.</returns>
    public static IEndpointConventionBuilder MapHub<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)] THub>(
        IEndpointRouteBuilder endpoints,
        [StringSyntax("Route")] string route,
        EventHostMetadata host,
        Action<HttpConnectionDispatcherOptions> configureConnections
    )
        where THub : Hub
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(host);

        ArgumentNullException.ThrowIfNull(configureConnections);

        var connections = endpoints.ServiceProvider.GetRequiredService<HubConnections>();
        var dispatcher = new HttpConnectionDispatcherOptions();
        // The generated hub is nested in the event host.
        var eventHost = ( typeof(THub).DeclaringType ?? typeof(THub) ).FullName!;
        var hub = endpoints.MapHub<THub>(
            route,
            options =>
            {
                // First, so that what the host sets itself wins.
                options.CloseOnAuthenticationExpiration = connections.CloseOnAuthenticationExpiration;
                configureConnections(options);
                dispatcher = options;
            }
        );
        hub.Add(
            endpoint =>
            {
                if (endpoint.Metadata.Any(m => m is AuthenticationRefreshMetadata) || endpoint.RequestDelegate is not { } next) return;
                if (endpoint.Metadata.Any(m => m is NegotiateMetadata))
                {
                    endpoint.RequestDelegate = context => connections.NegotiateAsync(context, next, dispatcher);
                    return;
                }

                endpoint.RequestDelegate = context => connections.ConnectAsync(context, next, dispatcher, eventHost);
                endpoint.DisplayName = $"{host.Name} (SignalR)";
                endpoint.Metadata.Add(host);
            }
        );
        return hub;
    }
}
