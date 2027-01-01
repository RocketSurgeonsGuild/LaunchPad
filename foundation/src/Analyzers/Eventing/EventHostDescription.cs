using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>What only a transport knows about one event of a host. Every JSON text is an object; see <c>EventListing</c> in Foundation.</summary>
internal sealed record EventListingDescription
{
    /// <summary>Whether the application receives the event; it sends it otherwise.</summary>
    public bool Receives { get; init; }

    /// <summary>Where the event goes, for a host without an endpoint: the name of its topic.</summary>
    public string? Address { get; init; }

    /// <summary>The bindings of <see cref="Address" />.</summary>
    public string? AddressBindings { get; init; }

    /// <summary>The bindings of sending or receiving the event.</summary>
    public string? Bindings { get; init; }

    /// <summary>The bindings of the message that carries the event.</summary>
    public string? MessageBindings { get; init; }

    /// <summary>The JSON schema of what travels beside the event.</summary>
    public string? Headers { get; init; }
}

/// <summary>What only a transport knows about a host. Every JSON text is an object; see <c>EventHostMetadata</c> in Foundation.</summary>
/// <param name="Protocol">The protocol the documents name: <c>sse</c>.</param>
/// <param name="Listing">Describes one of the host's events.</param>
internal sealed record EventHostDescription(string Protocol, Func<EventHostModel, EventListingModel, EventListingDescription> Listing)
{
    /// <summary>The host name of the server the events go through, when it isn't the application.</summary>
    public string? Server { get; init; }

    /// <summary>The route of the host's endpoint, for a transport that has one.</summary>
    public string? Route { get; init; }

    /// <summary>The bindings of the endpoint.</summary>
    public string? AddressBindings { get; init; }

    /// <summary>The method that makes the bindings of the endpoint from the application's services, when only the running application knows them.</summary>
    public CodeExpression? AddressBindingsFactory { get; init; }
}

/// <summary>
///     Writes what the AsyncAPI documents say about an event host, in LaunchPad's own model (<c>EventHostMetadata</c> in Foundation), so that no
///     generated code depends on the library the documents are written with (docs/adr/0021-bielu-writes-the-asyncapi-documents.md). The generator
///     of each transport puts <see cref="Member" /> in the host's class, calls <see cref="Register" /> in its <c>Add{Host}</c>, and, when the host
///     has an endpoint, adds <see cref="Field" /> to the endpoint's metadata: the documents take the route from there.
/// </summary>
internal static class EventHostDescriptionEmit
{
    private const string Events = "global::" + EventNames.Namespace;

    /// <summary>The field of the host's class that holds the description; a name the class itself or a member of it would not have.</summary>
    public const string Field = "__Metadata";

    /// <summary>The field that holds the description.</summary>
    public static CodeMember Member(EventHostModel host, EventHostDescription description) =>
        ApiSyntax.Field(
                      Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.StaticKeyword, SyntaxKind.ReadOnlyKeyword),
                      Type($"{Events}.EventHostMetadata"),
                      Field,
                      New(
                          Type($"{Events}.EventHostMetadata"),
                          [Literal(host.Name), NewArray(Type($"{Events}.EventListing"), host.Events.Select(listing => Listing(listing, description.Listing(host, listing))))],
                          [
                              ("FullName", Literal(host.FullName)),
                              .. Set(
                                  ("Description", host.Description),
                                  ("Protocol", description.Protocol),
                                  ("Server", description.Server),
                                  ("Route", description.Route),
                                  ("AddressBindings", description.AddressBindings)
                              ),
                              .. description.AddressBindingsFactory is { } factory ? new[] { ("AddressBindingsFactory", factory) } : [],
                              .. host.AccessRules.IsEmpty ? [] : new[] { ("RequiredScopes", NewArray(Type("string[]"), host.RequiredScopes.Select(scopes => NewArray(Type("string"), scopes.Select(scope => (CodeExpression)Literal(scope)))))) },
                              .. host.AccessRules.IsEmpty || !host.AuthenticationSchemes.Any() ? [] : new[] { ("AuthenticationSchemes", NewArray(Type("string"), host.AuthenticationSchemes.Select(scheme => (CodeExpression)Literal(scheme)))) },
                          ]
                      )
                  )
                 .Summary($"What <see cref=\"{host.Identifier}\" /> {Verb(host)}, how, and where.");

    private static string Verb(EventHostModel host) =>
        (host.Events.Any(listing => listing.IsReceived), host.Events.Any(listing => !listing.IsReceived)) switch
        {
            (true, true) => "sends and receives",
            (true, false) => "receives",
            _ => "sends",
        };

    /// <summary>Registers the description, once however often it is called.</summary>
    /// <param name="services">The service collection.</param>
    public static CodeStatement Register(CodeExpression services) =>
        Statement(Invoke(ApiSyntax.Member($"{Events}.EventHostServiceCollectionExtensions", "AddEventHost"), services, Id(Field)));

    private static CodeExpression Listing(EventListingModel listing, EventListingDescription description) =>
        New(
            Type($"{Events}.EventListing"),
            [],
            [
                ("EventType", TypeOf(Type(listing.Type))),
                ("Name", Literal(listing.Name)),
                ("DocumentName", Literal(listing.DocumentName)),
                .. description.Receives ? new[] { ("Direction", ApiSyntax.Member($"{Events}.EventDirection", "Receive")) } : [],
                .. Set(("Description", listing.Description)),
                .. listing.Deprecation is { } deprecation ? new[] { ("Deprecation", Deprecation(deprecation)) } : [],
                .. Set(
                    ("Address", description.Address),
                    ("AddressBindings", description.AddressBindings),
                    ("Bindings", description.Bindings),
                    ("MessageBindings", description.MessageBindings),
                    ("Headers", description.Headers)
                ),
            ]
        );

    private static CodeExpression Deprecation(EventDeprecationModel deprecation) =>
        New(
            Type($"{Events}.EventDeprecation"),
            [],
            Set(("Message", deprecation.Message), ("Date", deprecation.Date), ("Sunset", deprecation.Sunset), ("Link", deprecation.Link))
        );

    // Only what is known, so the generated code says no more than the description does.
    private static IEnumerable<(string Name, CodeExpression Value)> Set(params (string Name, string? Value)[] values) =>
        values.Where(v => v.Value is { }).Select(v => (v.Name, (CodeExpression)Literal(v.Value)));
}
