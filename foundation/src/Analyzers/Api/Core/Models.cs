using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>Who an operation is for, as <c>ApiAudience</c> says on <c>[Operation&lt;T&gt;]</c>, in the same order.</summary>
internal enum OperationAudience
{
    Internal = 0,
    Private = 1,
    Public = 2,
}

internal enum BindingSource
{
    Route,
    Query,
    Header,
    Body,
    Service,
    Ignored,
}

/// <summary>How a server turns a route, query or header string into a member's value.</summary>
internal enum ParseKind
{
    None,
    String,
    Enum,
    Uri,

    /// <summary>The type implements <c>IParsable&lt;T&gt;</c>: <c>T.TryParse(value, CultureInfo.InvariantCulture, out var result)</c>.</summary>
    Parsable,

    /// <summary>
    ///     The type implements <c>IParsable&lt;T&gt;</c> explicitly, as <c>bool</c> and <c>char</c> do: its <c>TryParse</c> can only be called
    ///     through a type parameter, which <c>ApiBinding.TryParse&lt;T&gt;(value, out var result)</c> does.
    /// </summary>
    ParsableExplicitly,

    /// <summary>A static <c>TryParse(string, IFormatProvider, out T)</c> outside <c>IParsable&lt;T&gt;</c>.</summary>
    TryParseWithProvider,

    /// <summary>A static <c>TryParse(string, out T)</c>.</summary>
    TryParse,
}

internal sealed record MemberModel(
    string Name,
    string WireName,
    string Type,
    string TypeWithoutNullable,
    BindingSource Source,
    bool IsNullable,
    bool IsCollection,
    bool CanAssign,
    bool CanInit,
    int ConstructorIndex,
    ParseKind ParseKind,
    string? ParseType,
    EquatableArray<SchemaRuleModel> Rules,
    string? Summary,
    // [IfMatch]: the member is read from the If-Match header as an entity tag, without its quotes, and converted to its type. A member that is a list takes all of them.
    EntityTagKind EntityTag = EntityTagKind.None,
    // The type an [IfMatch] member parses to, without its nullability: the header's text is bound as a string.
    string? EntityTagType = null,
    // How an [IfMatch] member takes the entity tags of the header.
    EntityTagCount EntityTagCount = EntityTagCount.One,
    // An array of a Nullable<T>: an empty value among the others is null.
    bool HasNullableItems = false,
    // A type whose default is null, though the member itself isn't nullable.
    bool DefaultIsNull = false
)
{
    public bool IsEntityTag => EntityTag != EntityTagKind.None;

    // An [IfMatch] member that isn't nullable: the request must carry an entity tag, and the server answers 428 Precondition Required when
    // it has none (no If-Match, or *).
    public bool IsRequiredEntityTag => IsEntityTag && !IsNullable;
}

/// <summary>How an entity tag member is read from the <c>If-Match</c> header and written as the <c>ETag</c> header.</summary>
internal enum EntityTagKind
{
    /// <summary>Not an entity tag member.</summary>
    None,

    /// <summary>A string, the entity tag's text.</summary>
    String,

    /// <summary>A <c>byte[]</c>, as base 64.</summary>
    Bytes,

    /// <summary>A value type that is <c>ISpanParsable&lt;T&gt;</c> and <c>ISpanFormattable</c>, with the invariant culture.</summary>
    Value,

    /// <summary>A reference type that is <c>ISpanParsable&lt;T&gt;</c> and <c>ISpanFormattable</c>, with the invariant culture.</summary>
    Object,
}

/// <summary>How many entity tags an <c>[IfMatch]</c> member takes.</summary>
internal enum EntityTagCount
{
    /// <summary>One: a header that lists several is answered 400.</summary>
    One,

    /// <summary>All of the header, in a member a <c>List&lt;T&gt;</c> can be assigned to.</summary>
    List,

    /// <summary>All of the header, in an array.</summary>
    Array,
}

/// <summary>A property's camel-cased name on the wire and its XML documentation summary, the description of its schema.</summary>
internal sealed record DescriptionModel(string WireName, string Summary);

/// <summary>
///     One validation rule of a member as the OpenAPI schema states it, read at compile time: the <c>ApiSchemaRule</c> method the
///     generated transformer calls (<c>Required</c>, <c>MinLength</c>, <c>Minimum</c>, …) and its arguments, already formatted.
/// </summary>
internal sealed record SchemaRuleModel(string Method, EquatableArray<string> Arguments);

/// <summary>What an access rule on a request asks of the caller.</summary>
internal enum AccessRuleKind
{
    /// <summary><c>[RequireSignedIn]</c>: only that somebody is signed in, which every other rule asks too.</summary>
    SignedIn,

    /// <summary><c>[RequireScope]</c>: every one of the names.</summary>
    AllScopes,

    /// <summary><c>[RequireAnyScope]</c>: one of the names.</summary>
    AnyScope,

    /// <summary><c>[RequirePolicy]</c>: the policy of the one name, whose requirements only the running application knows.</summary>
    Policy,

    /// <summary>A rule the generators don't know, of which they can say only that the caller has to be signed in.</summary>
    Other,
}

/// <summary>
///     One access rule of a request (<c>Rocket.Surgery.LaunchPad.Authorization</c>), its own or one of its base classes'. All the rules of a
///     request have to pass.
/// </summary>
/// <param name="Kind">What the rule asks.</param>
/// <param name="Names">The scopes, or the one policy.</param>
/// <param name="IsReadable">
///     False where a name can't be read when the server is generated, such as a constant another source generator writes. The running
///     application asks the rule all the same, but nothing may be published as if <paramref name="Names" /> were all of it.
/// </param>
internal sealed record AccessRuleModel(AccessRuleKind Kind, EquatableArray<string> Names, bool IsReadable);

/// <summary>
///     What every transport reads of an operation: its request, what the request answers, who may call it and what is said of it. Each transport has a
///     record of its own that derives from this one, with what only it needs (<c>HttpOperation</c>, <c>GrpcServiceOperation</c>,
///     <c>GrpcProtoOperation</c>, <c>GraphQLOperation</c>), and gets no other.
/// </summary>
/// <param name="Name">The operation's name, from its request's.</param>
/// <param name="RequestType">The request, fully qualified.</param>
/// <param name="RequestDisplayName">The request as a message names it.</param>
/// <param name="InputType">The type the transport carries in place of the request, whose <c>Create()</c> makes it.</param>
/// <param name="Kind">How the request is answered.</param>
/// <param name="ResponseType">The response, or a union's value case.</param>
/// <param name="ResponseTypeNotNull">The response's type where it isn't null.</param>
/// <param name="ResponseNullable">Whether the answer can be null.</param>
/// <param name="ResponseIsNullableValueType">Whether the response is a <c>Nullable&lt;T&gt;</c>.</param>
/// <param name="Union">The union the handler returns, whose error cases each transport answers in its own shape.</param>
/// <param name="Policies">The policies the caller has to pass, all of them. As the roles, only the operation's endpoint or field asks for them.</param>
/// <param name="Roles">The roles of which the caller has to have one.</param>
/// <param name="AllowAnonymous">Whether callers that aren't signed in are answered.</param>
/// <param name="AccessRules">The access rules on the request, which the mediator checks however the request arrives.</param>
/// <param name="Summary">One line about the operation. A gRPC contract has no place for it.</param>
/// <param name="Description">More about the operation.</param>
/// <param name="IsDeprecated">The request is <c>[Obsolete]</c>: the operation is deprecated on every transport.</param>
/// <param name="DeprecationMessage">The message of the <c>[Obsolete]</c>, if it has one.</param>
/// <param name="NamesObsolete">The request, the response or an error case is <c>[Obsolete]</c>, or has a member that is or whose type is.</param>
internal record OperationModel(
    string Name,
    string RequestType,
    string RequestDisplayName,
    string? InputType,
    MediatorRequestShape Kind,
    string? ResponseType,
    string? ResponseTypeNotNull,
    bool ResponseNullable,
    bool ResponseIsNullableValueType,
    UnionModel? Union,
    EquatableArray<string> Policies,
    EquatableArray<string> Roles,
    bool AllowAnonymous,
    EquatableArray<AccessRuleModel> AccessRules,
    string? Summary,
    string? Description,
    bool IsDeprecated,
    string? DeprecationMessage,
    bool NamesObsolete
)
{
    /// <summary>The request states an access rule, so a caller who isn't signed in is always refused.</summary>
    public bool HasAccessRules => !AccessRules.IsEmpty;

    /// <summary>The type the transport carries: the input type when one is declared, otherwise the request.</summary>
    public string WireType => InputType ?? RequestType;

    /// <summary>The item type a stream operation's handler produces: the union for a stream of unions, otherwise the response, null included.</summary>
    public string? StreamItemType => Union is { } union ? union.Nullable ? union.Type + "?" : union.Type : ResponseType;
}

/// <summary>An operation with an endpoint of its own in ASP.NET Core, which its authorization middleware guards: one of HTTP or gRPC.</summary>
internal abstract record EndpointOperation : OperationModel
{
    protected EndpointOperation(OperationRead read)
        : base(read.Shared)
    {
        AuthenticationSchemes = read.Authorization.AuthenticationSchemes;
        GuardsEndpoint = HasAccessRules && read.Operation.Host.HasEndpointAccess;
    }

    /// <summary>What authenticates the caller in place of the application's default scheme.</summary>
    public EquatableArray<string> AuthenticationSchemes { get; }

    /// <summary>
    ///     Whether the endpoint asks the access rules of the request, before anything of the call is read: the project references
    ///     Rocket.Surgery.LaunchPad.Authorization.AspNetCore, whose <c>[RequireAccessOf&lt;TRequest&gt;]</c> does. Without it the mediator alone refuses.
    /// </summary>
    public bool GuardsEndpoint { get; }
}

/// <summary>What every transport reads of an operation host. Each has a record of its own that derives from this one, with its operations.</summary>
/// <param name="Namespace">The host's namespace, if it has one.</param>
/// <param name="Name">The name of the host's class.</param>
/// <param name="FullyQualifiedName">The host's class, fully qualified.</param>
/// <param name="Accessibility">Its accessibility, as a keyword.</param>
/// <param name="HasMediator">The project references Keryx. Without it (LPAD1002) the host serves nothing and has no operations.</param>
internal record HostModel(string? Namespace, string Name, string FullyQualifiedName, string Accessibility, bool HasMediator);

/// <summary>An operation host with what its transport reads of each operation.</summary>
internal abstract record HostModel<TOperation> : HostModel
    where TOperation : OperationModel, IEquatable<TOperation>
{
    protected HostModel(HostModel shared, EquatableArray<TOperation> operations)
        : base(shared) => Operations = operations;

    public EquatableArray<TOperation> Operations { get; init; }
}

/// <summary>The names of the documents that describe an application's operations (OpenAPI) and events (AsyncAPI), which are the same (ADR-0018).</summary>
internal static class DocumentNames
{
    /// <summary>The document of an audience and version: <c>public-v2</c>, or <c>internal</c> without a version.</summary>
    public static string For(OperationAudience audience, string? version)
    {
        var name = audience switch
        {
            OperationAudience.Internal => "internal",
            OperationAudience.Private => "private",
            OperationAudience.Public => "public",
            _ => "internal",
        };
        return version is { Length: > 0 } ? name + "-" + RouteText.VersionSegment(version) : name;
    }
}

internal static class RouteText
{
    /// <summary>
    ///     The path segment of an API version: <c>v</c> and the version, without a minor version of 0, so "2.0" is <c>v2</c> and "2.1" is
    ///     <c>v2.1</c>. A status ("2.0-beta") stays.
    /// </summary>
    public static string VersionSegment(string version)
    {
        version = version.Trim().TrimStart('v', 'V');
        var status = version.IndexOf('-');
        var number = status < 0 ? version : version[..status];
        var suffix = status < 0 ? "" : version[status..];
        var dot = number.IndexOf('.');
        if (dot > 0 && number[( dot + 1 )..] == "0") number = number[..dot];
        return "v" + number + suffix;
    }

    public static string Join(params string?[] parts) =>
        string.Join("/", parts.Where(p => p is { Length: > 0 }).Select(p => p!.Trim('/')).Where(p => p.Length > 0));

    /// <summary>Route tokens in order: {id}, {id:guid}, {id?} and {*rest} all yield the name.</summary>
    public static IEnumerable<string> Tokens(string route)
    {
        var start = -1;
        for (var i = 0; i < route.Length; i++)
        {
            if (route[i] == '{')
            {
                start = i + 1;
            }
            else if (route[i] == '}' && start >= 0)
            {
                var token = route[start..i].TrimStart('*');
                var end = token.IndexOfAny([':', '?', '=']);
                yield return end >= 0 ? token[..end] : token;
                start = -1;
            }
        }
    }
}
