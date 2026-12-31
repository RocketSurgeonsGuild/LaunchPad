namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>Who an operation is for, as <c>ApiAudience</c> says on <c>[Operation&lt;T&gt;]</c>, in the same order.</summary>
internal enum OperationAudience
{
    Internal = 0,
    Private = 1,
    Public = 2,
}

internal enum RequestKind
{
    Infer = 0,
    Unary = 1,
    Void = 2,
    Stream = 3,
}

/// <summary>The page shape of a response: none, Foundation's <c>CursorPage&lt;T&gt;</c> or its <c>OffsetPage&lt;T&gt;</c>.</summary>
internal enum PageKind
{
    None,
    Cursor,
    Offset,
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

internal sealed record OperationModel(
    string Name,
    string RequestType,
    string RequestDisplayName,
    bool RequestSupportsWith,
    string? InputType,
    RequestKind Kind,
    string? ResponseType,
    string? ResponseTypeNotNull,
    bool ResponseNullable,
    bool ResponseIsNullableValueType,
    bool ResponseIsUnit,
    EquatableArray<string> ResponseMembers,
    HttpVerb Verb,
    int SuccessStatusCode,
    string Route,
    EquatableArray<string> RouteTokens,
    EquatableArray<MemberModel> Members,
    bool CanConstruct,
    string? Summary,
    string? Description,
    string EndpointName,
    EquatableArray<string> Tags,
    EquatableArray<string> Policies,
    EquatableArray<string> Roles,
    EquatableArray<string> AuthenticationSchemes,
    bool AllowAnonymous,
    string? Version,
    // The request whose operation the Location points at: the target of [Creates], or of [Starts<T>] when StartsWork is set.
    string? CreatedLocationRequest,
    string? CreatedLocationRoute,
    EquatableArray<string> CreatedLocationTokens,
    string GraphQLField,
    bool GraphQLIsQuery,
    string? ResponseGraphQLName,
    string WireGraphQLName,
    bool WireNeedsGraphQLName,
    bool RequestIsMessage,
    bool ResponseIsMessage,
    bool RequestIsStruct,
    bool ResponseIsStruct,
    UnionModel? Union,
    string? WireSummary = null,
    string? ResponseSummary = null,
    EquatableArray<DescriptionModel> ResponseDescriptions = default,
    RpcModel? Rpc = null,
    // The [ETag] member of the response, which the HTTP servers send as the ETag header of a successful answer.
    string? ETagMember = null,
    // The request is [Obsolete]: the operation is deprecated on every transport, with the attribute's message (null when it has none).
    bool IsDeprecated = false,
    string? DeprecationMessage = null,
    // [Starts<T>] on the response: the work is accepted and finishes later, so the HTTP servers answer 202 with a Location for T's operation,
    // which CreatedLocationRequest names, as it names the target of [Creates].
    bool StartsWork = false,
    // The [RetryAfter] member of the response, which the HTTP servers send as the Retry-After header of a successful answer.
    string? RetryAfterMember = null,
    // A response that is one of Foundation's pages: the HTTP servers send its Link header, which sets PageParameter (the query string name of
    // the request's After or Page member) and keeps the request's other query parameters.
    PageKind Paging = PageKind.None,
    string? PageParameter = null,
    // Who the operation is for: on an HTTP host, the OpenAPI document that describes it.
    OperationAudience Audience = OperationAudience.Internal,
    // [Deprecated] on the [Obsolete] request: the day it is deprecated from and the day it stops answering (yyyy-MM-dd, midnight UTC), and
    // where to read about it. The HTTP servers send them as its Deprecation, Sunset and Link headers, in place of its version's policies.
    string? DeprecatedOn = null,
    string? SunsetOn = null,
    string? DeprecationLink = null,
    // The access rules on the request, which the mediator checks however the request arrives. Policies, Roles and AuthenticationSchemes are the
    // operation's own settings, which only its endpoint asks.
    EquatableArray<AccessRuleModel> AccessRules = default,
    // [AllowAnonymousRequest] without a rule: the mediator lets anyone send the request. It doesn't open the endpoint, as AllowAnonymous does.
    bool AllowsAnonymousRequest = false,
    // The type a JSON context has to declare for the response, or for one item of a stream: as ResponseTypeNotNull, but without the nullable
    // annotations of its type arguments, which no context tells apart.
    string? ResponseJsonType = null,
    // The request, the response or an error case is [Obsolete], or has a member that is or whose type is.
    bool NamesObsolete = false
)
{
    public bool HasBody => Verb is HttpVerb.Post or HttpVerb.Put or HttpVerb.Patch;

    /// <summary>
    ///     A GET whose response has an <c>[ETag]</c> member: the HTTP servers send <c>Cache-Control: private, no-cache</c> with its answer, and
    ///     answer 304 without the body when <c>If-None-Match</c> matches the entity tag (ADR-0015).
    /// </summary>
    public bool IsConditionalGet => Verb == HttpVerb.Get && ETagMember is { };

    /// <summary>The operation names a policy, roles or authentication schemes and doesn't allow anonymous callers: it can answer 401 and 403.</summary>
    public bool RequiresAuthorization => !AllowAnonymous && ( !Policies.IsEmpty || !Roles.IsEmpty || !AuthenticationSchemes.IsEmpty );

    /// <summary>The request states an access rule, so a caller who isn't signed in is always refused.</summary>
    public bool HasAccessRules => !AccessRules.IsEmpty;

    /// <summary>A GET whose answer is for the caller alone: the HTTP servers send <c>Cache-Control: private</c> unless something else set it.</summary>
    public bool IsPrivateGet => Verb == HttpVerb.Get && HasAccessRules;

    /// <summary>
    ///     The operation's description in the OpenAPI document: the request's remarks (or its <c>Description</c>), and the <c>[Obsolete]</c>
    ///     message of a deprecated request after them.
    /// </summary>
    public string? HttpDescription => IsDeprecated && DeprecationMessage is { Length: > 0 } message
        ? Description is { } description ? $"{description}\n\nDeprecated: {message}" : $"Deprecated: {message}"
        : Description;

    /// <summary>The reason a deprecated operation gives on GraphQL and in its description: the <c>[Obsolete]</c> message, or the GraphQL default.</summary>
    public string DeprecationReason => DeprecationMessage is { Length: > 0 } message ? message : "No longer supported.";

    /// <summary>The type the transport carries: the input type when one is declared, otherwise the request.</summary>
    public string WireType => InputType ?? RequestType;

    /// <summary>The item type a stream operation's handler produces: the union for a stream of unions, otherwise the response, null included.</summary>
    public string? StreamItemType => Union is { } union ? union.Nullable ? union.Type + "?" : union.Type : ResponseType;
}

/// <summary>
///     The rpc of a proto-first host's Grpc.Tools service base that an operation implements: its method (overridden by the generated host), its
///     proto messages and whether it streams its responses.
/// </summary>
internal sealed record RpcModel(string Method, string RequestMessage, string ResponseMessage, bool ServerStreaming);

/// <summary>
///     A ZeroAlloc.Mapping mapping the user declared: <c>[Map&lt;Source, Destination&gt;]</c> on <c>Mapper</c>, which gets <c>Mapper.Map(Source)</c>,
///     and with <c>InPlace</c> the update-in-place <c>Mapper.Map(Source, Destination)</c> the mapper declares, which sets settable properties.
/// </summary>
internal sealed record MappingModel(string Mapper, string Source, string Destination, bool DestinationIsProtoMessage, bool InPlace);

internal sealed record HostModel(
    string? Namespace,
    string Name,
    string FullyQualifiedName,
    string Accessibility,
    HostKind Kind,
    string Group,
    string RoutePrefix,
    string? Version,
    bool VersionInQueryString,
    bool DeclaresBaseType,
    string? DeclaredRoute,
    bool DeclaresApiController,
    bool DeclaresGraphQLType,
    bool HasApiVersioning,
    bool CanExportProto,
    bool HasOpenApi,
    // The project references Keryx. Without it (LPAD1002) the host serves nothing and has no operations.
    bool HasMediator,
    EquatableArray<OperationModel> Operations,
    // The server references Asp.Versioning.Http: the generated endpoints write the version headers of a route whose version is in the path,
    // and the dates of a [Deprecated] request, themselves.
    bool WritesVersionHeaders = false,
    // The project references Rocket.Surgery.LaunchPad.Authorization.AspNetCore, whose [RequireAccessOf<TRequest>] asks a request's rules at the
    // endpoint. Without it the mediator alone refuses.
    bool HasEndpointAccess = false,
    // The project references Rocket.Surgery.LaunchPad.Validation.AspNetCore: a request whose response has no case for the failures of its rules is
    // answered with that package's problem details.
    bool AnswersThrownFailures = false
)
{
    /// <summary>
    ///     The route the host's operations live under, e.g. api/rockets. A controller's own <c>[Route]</c> replaces prefix and group; its
    ///     <c>[controller]</c> token is the host's noun, as MVC fills it in.
    /// </summary>
    public string BaseRoute => DeclaredRoute is { } declared
        ? declared.Replace("[controller]", Naming.HostNoun(Name)).Trim('/')
        : RouteText.Join(RoutePrefix, Group);

    /// <summary>
    ///     The full route of one of the host's operations. A versioned operation of an HTTP host is mapped under its version, after the
    ///     prefix (<c>api/v2/rockets</c>), or in front of a controller's own <c>[Route]</c>; with <see cref="VersionInQueryString" /> the
    ///     version stays out of the path.
    /// </summary>
    public string Route(OperationModel operation) => VersionSegment(operation) is not { } segment
        ? RouteText.Join(BaseRoute, operation.Route)
        : DeclaredRoute is { }
            ? RouteText.Join(segment, BaseRoute, operation.Route)
            : RouteText.Join(RoutePrefix, segment, Group, operation.Route);

    /// <summary>The <c>v2</c> segment an operation is mapped under, or null when its version (if any) isn't in the path.</summary>
    public string? VersionSegment(OperationModel operation) =>
        VersionInQueryString || ( operation.Version ?? Version ) is not { Length: > 0 } version ? null : RouteText.VersionSegment(version);

    /// <summary>Whether the host's versions are read from the query string by Asp.Versioning, which the server references.</summary>
    public bool UsesAspVersioning => HasApiVersioning && VersionInQueryString;

    /// <summary>
    ///     The OpenAPI document that describes one of the host's operations: its audience, with the version after it when it has one
    ///     (<c>public-v2</c>, <c>internal</c>), whether the version is in the path or the query string.
    /// </summary>
    public string DocumentName(OperationModel operation) => DocumentNames.For(operation.Audience, operation.Version ?? Version);

    /// <summary>
    ///     Whether an operation writes its API group's version headers and its version's sunset and deprecation policies itself: its version is
    ///     in the path, which Asp.Versioning doesn't map, and the server references Asp.Versioning.Http.
    /// </summary>
    public bool ReportsVersion(OperationModel operation) => WritesVersionHeaders && VersionSegment(operation) is { };

    /// <summary>Whether an operation writes the dates of its <c>[Deprecated]</c> request, which needs Asp.Versioning.Http.</summary>
    public bool WritesDeprecation(OperationModel operation) => WritesVersionHeaders && operation.DeprecatedOn is { };

    /// <summary>Whether the endpoint of an operation asks the access rules of its request, before anything of the call is read.</summary>
    public bool GuardsEndpoint(OperationModel operation) => HasEndpointAccess && operation.HasAccessRules;

    /// <summary>Whether any operation of the host is mapped under a version segment.</summary>
    public bool HasVersionSegments => Operations.Any(o => VersionSegment(o) is { });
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

