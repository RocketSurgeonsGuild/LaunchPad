using Bielu.AspNetCore.AsyncApi.Services;
using Bielu.AspNetCore.AsyncApi.Transformers;

using ByteBard.AsyncAPI.Models;
using ByteBard.AsyncAPI.Models.Interfaces;

using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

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

    // Every schema is made before any is added: Bielu adds the schema of a type that contains itself under the same name, and leaves out one
    // whose name is taken.
    private static async Task<Dictionary<Type, AsyncApiMultiFormatSchema>> Schemas(
        AsyncApiDocument document,
        AsyncApiDocumentTransformerContext context,
        IEnumerable<Host> hosts,
        CancellationToken cancellationToken
    )
    {
        var options = context.ApplicationServices.GetRequiredService<IOptionsMonitor<AsyncApiOptions>>().Get(context.DocumentName);
        var json = options.AsyncApiJsonSchemaJsonOptions ?? context.ApplicationServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        var schemas = new Dictionary<Type, AsyncApiMultiFormatSchema>();
        var components = new Dictionary<string, AsyncApiJsonSchema>(StringComparer.Ordinal);
        foreach (var listing in hosts.SelectMany(static z => z.Events).DistinctBy(static z => z.EventType))
        {
            var schema = await context.GetOrCreateSchemaAsync(listing.EventType, cancellationToken).ConfigureAwait(false);
            schema.Deprecated |= listing.Deprecation is { };
            schema.Description ??= listing.Description;
            var name = options.CreateSchemaReferenceId(json.GetTypeInfo(listing.EventType));
            if (name is not { Length: > 0 })
            {
                schemas[listing.EventType] = new() { Schema = schema };
                continue;
            }

            // The key Bielu refers to a type that contains itself by.
            var key = char.ToLowerInvariant(name[0]) + UniqueName.Of(name[1..], static _ => false);
            components[key] = schema;
            schemas[listing.EventType] = new() { Schema = new AsyncApiJsonSchemaReference($"#/components/schemas/{key}") };
        }

        document.Components ??= new();
        document.Components.Schemas ??= new Dictionary<string, AsyncApiMultiFormatSchema>();
        foreach (var (key, schema) in components) document.Components.Schemas[key] = new() { Schema = schema };
        return schemas;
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
                foreach (var listing in host.Events) Operation(name, listing, channel);
            }

            if (host.Description.Route is { }) return;
            foreach (var listing in host.Events)
            {
                if (listing.Address is not { Length: > 0 } address) continue;
                Operation(name, listing, Channel(host.Description, address, address, null, listing.AddressBindings, null));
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

        private void Operation(string host, EventListing listing, string channel)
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
            if (listing.Deprecation is { } deprecation)
            {
                if (deprecation.Date is { } date) operation.Extensions["x-deprecation-date"] = JsonText.Text(date);
                if (deprecation.Sunset is { } sunset) operation.Extensions["x-sunset-date"] = JsonText.Text(sunset);
                if (deprecation.Link is { } link) operation.ExternalDocs = new() { Description = "The deprecation of this event.", Url = new(link, UriKind.RelativeOrAbsolute) };
            }

            document.Operations[UniqueName.Of($"{host}.{( receives ? "receive" : "send" )}.{listing.Name}", document.Operations.ContainsKey)] = operation;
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
