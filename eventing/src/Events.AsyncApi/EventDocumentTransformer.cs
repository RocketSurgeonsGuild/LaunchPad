using Bielu.AspNetCore.AsyncApi.Services;
using Bielu.AspNetCore.AsyncApi.Transformers;

using ByteBard.AsyncAPI.Models;
using ByteBard.AsyncAPI.Models.Interfaces;

using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.AsyncApi;

/// <summary>
///     Writes what the event hosts say of themselves (<see cref="EventHostMetadata" />) into an AsyncAPI document: the only place that turns
///     LaunchPad's description into the object model of the library that writes the documents. It knows no transport.
/// </summary>
/// <remarks>
///     <para>
///         A host with an endpoint is one channel, whose address is the route the endpoint is mapped to, and which has a message for each event.
///         An event with an address of its own has a channel for it, shared by every host that names the same one. Each event a host lists is an
///         operation, which has what the document says of the event on that host: its deprecation and the transport's bindings.
///     </para>
///     <para>The schemas are the document's components, so a client generator names each type once.</para>
/// </remarks>
internal sealed class EventDocumentTransformer : IAsyncApiDocumentTransformer
{
    /// <inheritdoc />
    public async Task TransformAsync(AsyncApiDocument document, AsyncApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        // A worker service has no endpoints.
        var endpoints = context.ApplicationServices.GetService<EndpointDataSource>()?.Endpoints.OfType<RouteEndpoint>().ToArray() ?? [];
        var hosts = context.ApplicationServices.GetServices<EventHostMetadata>()
                           .Where(static z => z.Protocol is { })
                           .Select(
                                z => new Host(
                                    z,
                                    [.. z.Events.Where(listing => string.Equals(listing.DocumentName, context.DocumentName, StringComparison.OrdinalIgnoreCase))],
                                    // The description on the endpoint is the one that is registered.
                                    [.. endpoints.Where(endpoint => endpoint.Metadata.GetOrderedMetadata<EventHostMetadata>().Contains(z, ReferenceEqualityComparer.Instance)).Select(static endpoint => endpoint.RoutePattern)]
                                )
                            )
                           // Nobody can connect to a host whose endpoint isn't mapped.
                           .Where(static z => z.Events.Count > 0 && ( z.Description.Route is null || z.Routes.Count > 0 ))
                           .ToArray();

        document.DefaultContentType ??= "application/json";
        var schemas = await Schemas(document, context, hosts, cancellationToken).ConfigureAwait(false);
        var writer = new Writer(document, schemas, Web(document), context.ApplicationServices);
        foreach (var host in hosts) writer.Write(host);
    }

    private static Task<Dictionary<Type, AsyncApiMultiFormatSchema>> Schemas(
        AsyncApiDocument document,
        AsyncApiDocumentTransformerContext context,
        IEnumerable<Host> hosts,
        CancellationToken cancellationToken
    )
    {
        var options = context.ApplicationServices.GetRequiredService<IOptionsMonitor<AsyncApiOptions>>().Get(context.DocumentName);
        var json = options.AsyncApiJsonSchemaJsonOptions ?? context.ApplicationServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        return new EventSchemas(context, options, json, cancellationToken).Add(document, hosts.SelectMany(static z => z.Events).DistinctBy(static z => z.EventType));
    }

    /// <summary>
    ///     Takes out the server Bielu makes of the request, whose host is a URL, which the specification doesn't allow, and whose protocol is
    ///     HTTP rather than the transport's. In development, a document made without a request has the server's addresses, without a protocol.
    /// </summary>
    private static AsyncApiServer Web(AsyncApiDocument document)
    {
        document.Servers ??= new Dictionary<string, AsyncApiServer>();
        AsyncApiServer? made = null;
        foreach (var (key, server) in document.Servers.ToArray())
        {
            if (server.Host?.Contains("://", StringComparison.Ordinal) != true && server.Protocol is { Length: > 0 }) continue;
            document.Servers.Remove(key);
            made ??= server;
        }

        if (made?.Host is { Length: > 0 } text && Uri.TryCreate(text.Contains("://", StringComparison.Ordinal) ? text : "http://" + text, UriKind.Absolute, out var url))
        {
            return new() { Host = url.Authority, PathName = url.AbsolutePath is { Length: > 1 } path ? path : null };
        }

        // The build writes the document, and nothing knows yet where the application will run.
        return new() { Host = "{host}", Description = "Where the application runs." };
    }

    private sealed record Host(EventHostMetadata Description, IReadOnlyList<EventListing> Events, IReadOnlyList<RoutePattern> Routes);

    private sealed class Writer(AsyncApiDocument document, Dictionary<Type, AsyncApiMultiFormatSchema> schemas, AsyncApiServer web, IServiceProvider services)
    {
        // The servers of each protocol and server name, by their keys.
        private readonly Dictionary<(string Protocol, string? Server), string[]> _servers = [];

        private readonly Dictionary<(string Protocol, string? Server, string Address), string> _channels = [];

        // The type behind each message, as two hosts can list two types under one name at one address.
        private readonly Dictionary<(string Channel, string Name, Type Type), string> _messages = [];

        public void Write(Host host)
        {
            var name = host.Description.Name;
            var bindings = host.Description.AddressBindingsFactory?.Invoke(services) ?? host.Description.AddressBindings;
            foreach (var route in host.Routes)
            {
                var channel = Channel(host.Description, name, Address(route), host.Description.Description, bindings, route);
                foreach (var listing in host.Events) Operation(host.Description, listing, channel);
            }

            if (host.Description.Route is { }) return;
            foreach (var listing in host.Events)
            {
                if (listing.Address is not { Length: > 0 } address) continue;
                Operation(host.Description, listing, Channel(host.Description, address, address, null, listing.AddressBindings, null));
            }
        }

        private string Channel(EventHostMetadata host, string name, string address, string? description, string? bindings, RoutePattern? route)
        {
            document.Channels ??= new Dictionary<string, AsyncApiChannel>();
            var identity = (host.Protocol!, host.Server, address);
            if (_channels.TryGetValue(identity, out var known)) return known;
            var key = _channels[identity] = UniqueName.Of(name, document.Channels.ContainsKey);
            document.Channels[key] = new()
            {
                Address = address,
                Description = description,
                Servers = [.. Servers(host).Select(static z => new AsyncApiServerReference($"#/servers/{z}"))],
                Parameters = ( route?.Parameters ?? [] ).ToDictionary(static z => z.Name, static _ => new AsyncApiParameter()),
                Bindings = JsonText.Bindings<IChannelBinding>(bindings),
            };
            return key;
        }

        private void Operation(EventHostMetadata host, EventListing listing, string channel)
        {
            document.Operations ??= new Dictionary<string, AsyncApiOperation>();
            var receives = listing.Direction == EventDirection.Receive;
            var message = Message(listing, channel);
            var operation = new AsyncApiOperation
            {
                Action = receives ? AsyncApiAction.Receive : AsyncApiAction.Send,
                Channel = new($"#/channels/{channel}"),
                Description = Description(listing),
                Messages = [new($"#/channels/{channel}/messages/{message}")],
                Bindings = JsonText.Bindings<IOperationBinding>(listing.Bindings),
            };
            if (host.RequiredScopes is { Count: > 0 } sets) operation.Security = Security(sets, host.AuthenticationSchemes);
            if (listing.Deprecation is { } deprecation)
            {
                if (deprecation.Date is { } date) operation.Extensions["x-deprecation-date"] = JsonText.Text(date);
                if (deprecation.Sunset is { } sunset) operation.Extensions["x-sunset-date"] = JsonText.Text(sunset);
                if (deprecation.Link is { } link) operation.ExternalDocs = new() { Description = "The deprecation of this event.", Url = new(link, UriKind.RelativeOrAbsolute) };
            }

            document.Operations[UniqueName.Of($"{host.Name}.{( receives ? "receive" : "send" )}.{listing.Name}", document.Operations.ContainsKey)] = operation;
        }

        // Each entry is a scheme and what a client needs of it, and one of them is enough. The document's own schemes are used: those with scopes
        // (OAuth 2.0 and OpenID Connect) where there are any. Without one it is a bearer token. Another scheme has no member for scopes. A document can
        // have a broker's scheme too, which no endpoint takes, and an endpoint that names its schemes takes no other.
        private List<AsyncApiSecurityScheme> Security(IReadOnlyList<IReadOnlyList<string>> sets, IReadOnlyList<string> accepted)
        {
            var all = ( document.Components?.SecuritySchemes ?? new Dictionary<string, AsyncApiSecurityScheme>() ).Where(static z => IsOfEndpoint(z.Value)).OrderBy(static z => z.Key, StringComparer.Ordinal).ToArray();
            AsyncApiSecurityScheme[] named = [.. all.Where(z => accepted.Contains(z.Key, StringComparer.OrdinalIgnoreCase)).Select(static z => z.Value)];
            AsyncApiSecurityScheme[] declared = [.. all.Select(static z => z.Value)];
            AsyncApiSecurityScheme[] scoped = [.. declared.Where(HasScopes)];
            var schemes = named is not [] ? named
                // The document doesn't describe it, and a client that used another one would be refused.
                : accepted is not [] ? [.. accepted.Select(static name => new AsyncApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = name, Description = $"The authentication scheme {name} of the application." })]
                : scoped is not [] ? scoped
                : declared is not [] ? declared
                : [new() { Type = SecuritySchemeType.Http, Scheme = "bearer", Description = "A bearer token." }];
            return [.. schemes.SelectMany(scheme => sets.Select(scopes => With(scheme, scopes)))];
        }

        private static bool IsOfEndpoint(AsyncApiSecurityScheme scheme) =>
            HasScopes(scheme) || scheme.Type is SecuritySchemeType.Http or SecuritySchemeType.HttpApiKey;

        private static bool HasScopes(AsyncApiSecurityScheme scheme) => scheme.Type is SecuritySchemeType.OAuth2 or SecuritySchemeType.OpenIdConnect;

        private static AsyncApiSecurityScheme With(AsyncApiSecurityScheme scheme, IReadOnlyList<string> scopes)
        {
            var needed = new AsyncApiSecurityScheme
            {
                Type = scheme.Type,
                Description = scheme.Description,
                Name = scheme.Name,
                In = scheme.In,
                Scheme = scheme.Scheme,
                BearerFormat = scheme.BearerFormat,
                Flows = scheme.Flows,
                OpenIdConnectUrl = scheme.OpenIdConnectUrl,
                Extensions = scheme.Extensions.ToDictionary(),
            };
            if (HasScopes(scheme)) needed.Scopes = scopes.ToHashSet(StringComparer.Ordinal);
            else if (scopes.Count > 0) needed.Extensions["x-scopes"] = JsonText.Texts(scopes);
            return needed;
        }

        private string Message(EventListing listing, string channel)
        {
            var identity = (channel, listing.Name, listing.EventType);
            if (_messages.TryGetValue(identity, out var known)) return known;
            var messages = document.Channels[channel].Messages;
            var key = _messages[identity] = UniqueName.Of(listing.Name, messages.ContainsKey);
            messages[key] = new()
            {
                Name = listing.Name,
                Description = Description(listing),
                ContentType = "application/json",
                Payload = schemas[listing.EventType],
                Headers = listing.Headers is { } headers ? JsonText.Schema(headers) : null,
                Bindings = JsonText.Bindings<IMessageBinding>(listing.MessageBindings),
            };
            return key;
        }

        // The servers the application configured for the protocol, or the one the description names.
        private string[] Servers(EventHostMetadata host)
        {
            var identity = (host.Protocol!, host.Server);
            if (_servers.TryGetValue(identity, out var known)) return known;
            var configured = document.Servers.Where(z => !_servers.Values.Any(own => own.Contains(z.Key)) && z.Value.Protocol == host.Protocol).Select(static z => z.Key).ToArray();
            if (configured.Length > 0) return _servers[identity] = configured;

            var key = UniqueName.Of(host.Protocol!, document.Servers.ContainsKey);
            var address = host.Server ?? web.Host;
            document.Servers[key] = new()
            {
                Host = address,
                PathName = host.Server is null ? web.PathName : null,
                Protocol = host.Protocol,
                Description = host.Server is null ? web.Description : null,
                Variables = Variables(address).ToDictionary(static z => z, static _ => new AsyncApiServerVariable()),
            };
            return _servers[identity] = [key];
        }
    }

    private static string? Description(EventListing listing) =>
        listing.Deprecation?.Message is { Length: > 0 } message ? listing.Description is { } description ? $"{description}\n\nDeprecated: {message}" : $"Deprecated: {message}" : listing.Description;

    // The names in braces of a server's host.
    private static IEnumerable<string> Variables(string host)
    {
        for (var open = host.IndexOf('{', StringComparison.Ordinal); open >= 0; open = host.IndexOf('{', open + 1))
        {
            var close = host.IndexOf('}', open);
            if (close < 0) yield break;
            yield return host[( open + 1 )..close];
        }
    }

    // A route as an address: its parameters keep only their names, as an address knows no constraint or default.
    private static string Address(RoutePattern route) =>
        "/" + string.Join(
            '/',
            route.PathSegments.Select(
                static segment => string.Concat(
                    segment.Parts.Select(
                        static part => part switch
                        {
                            RoutePatternLiteralPart literal => literal.Content,
                            RoutePatternSeparatorPart separator => separator.Content,
                            RoutePatternParameterPart parameter => $"{{{parameter.Name}}}",
                            _ => "",
                        }
                    )
                )
            )
        );
}
