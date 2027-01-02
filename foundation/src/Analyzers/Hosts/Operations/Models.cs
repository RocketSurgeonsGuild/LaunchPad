using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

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
    bool DefaultIsNull = false,
    // The default of the constructor's parameter that sets the member.
    string? ParameterDefault = null,
    // Whether it has to be set where the request is made.
    bool IsRequired = false,
    // The type of an idempotency key member, without its nullability: the Idempotency-Key header is bound as optional text, which the key is made of.
    string? KeyType = null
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
/// <param name="InputFilling">What the server fills in <paramref name="InputType" /> after it was read, if there is one.</param>
/// <param name="Filling">What the server fills in the request after it was read, or made from its input.</param>
/// <param name="NamesObsolete">The request, the response or an error case is <c>[Obsolete]</c>, or has a member that is or whose type is.</param>
/// <param name="Experimental">The IDs of the compiler's errors for what is <c>[Experimental]</c> in these.</param>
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
    RequestFilling? InputFilling,
    RequestFilling? Filling,
    bool NamesObsolete,
    EquatableArray<string> Experimental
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
