
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Http;

/// <summary>An operation as an HTTP server serves it, a Minimal API endpoint or a controller's action, and as its OpenAPI document describes it.</summary>
internal sealed record HttpOperation : EndpointOperation
{
    public HttpOperation(OperationRead read)
        : base(read) { }

    public required HttpVerb Verb { get; init; }
    public required int SuccessStatusCode { get; init; }

    /// <summary>The route after the host's own.</summary>
    public required string Route { get; init; }

    public required EquatableArray<string> RouteTokens { get; init; }

    /// <summary>The members of the request, each with where its value comes from.</summary>
    public required EquatableArray<MemberModel> Members { get; init; }

    /// <summary>Whether what the body carries can be changed with a <c>with</c> expression.</summary>
    public required bool RequestSupportsWith { get; init; }

    public required string EndpointName { get; init; }
    public required EquatableArray<string> Tags { get; init; }
    public required string? Version { get; init; }

    /// <summary>Who the operation is for, which decides the OpenAPI document that describes it.</summary>
    public required OperationAudience Audience { get; init; }

    /// <summary>
    ///     The request whose operation the Location points at: the target of <c>[Creates]</c>, or of <c>[Starts&lt;T&gt;]</c> when
    ///     <see cref="StartsWork" /> is set.
    /// </summary>
    public required string? CreatedLocationRequest { get; init; }

    /// <summary>The full route of that operation, once it is found (<see cref="CreatedLocations" />).</summary>
    public string? CreatedLocationRoute { get; init; }

    /// <summary>The members of the response that fill the values of <see cref="CreatedLocationRoute" />.</summary>
    public EquatableArray<string> CreatedLocationTokens { get; init; } = EquatableArray<string>.Empty;

    /// <summary>The names of the response's members, which can fill the values of a route.</summary>
    public required EquatableArray<string> ResponseMembers { get; init; }

    /// <summary><c>[Starts&lt;T&gt;]</c> on the response: the work is accepted and finishes later, so the answer is 202 with a Location for T's operation.</summary>
    public required bool StartsWork { get; init; }

    /// <summary>The <c>[ETag]</c> member of the response, sent as the ETag header of a successful answer.</summary>
    public required string? ETagMember { get; init; }

    /// <summary>The <c>[RetryAfter]</c> member of the response, sent as the Retry-After header of a successful answer.</summary>
    public required string? RetryAfterMember { get; init; }

    /// <summary>
    ///     A response that is one of Foundation's pages: its Link header sets <see cref="PageParameter" /> (the query string name of the request's
    ///     After or Page member) and keeps the request's other query parameters.
    /// </summary>
    public required PageKind Paging { get; init; }

    public required string? PageParameter { get; init; }

    /// <summary>
    ///     <c>[Deprecated]</c> on the <c>[Obsolete]</c> request: the day it is deprecated from (yyyy-MM-dd, midnight UTC), sent with the two below as
    ///     the Deprecation, Sunset and Link headers, in place of the policies of the operation's version.
    /// </summary>
    public required string? DeprecatedOn { get; init; }

    /// <summary>The day the operation stops answering.</summary>
    public required string? SunsetOn { get; init; }

    /// <summary>Where to read about the deprecation.</summary>
    public required string? DeprecationLink { get; init; }

    /// <summary>The summary of the type the body carries.</summary>
    public required string? WireSummary { get; init; }

    public required string? ResponseSummary { get; init; }
    public required EquatableArray<DescriptionModel> ResponseDescriptions { get; init; }

    /// <summary>
    ///     The type a JSON context has to declare for the response, or for one item of a stream: as the response's type, but without the nullable
    ///     annotations of its type arguments, which no context tells apart.
    /// </summary>
    public required string? ResponseJsonType { get; init; }

    public bool HasBody => Verb is HttpVerb.Post or HttpVerb.Put or HttpVerb.Patch;

    /// <summary>
    ///     A GET whose response has an <c>[ETag]</c> member: the HTTP servers send <c>Cache-Control: private, no-cache</c> with its answer, and
    ///     answer 304 without the body when <c>If-None-Match</c> matches the entity tag (ADR-0015).
    /// </summary>
    public bool IsConditionalGet => Verb == HttpVerb.Get && ETagMember is { };

    /// <summary>The operation names a policy, roles or authentication schemes and doesn't allow anonymous callers: it can answer 401 and 403.</summary>
    public bool RequiresAuthorization => !AllowAnonymous && ( !Policies.IsEmpty || !Roles.IsEmpty || !AuthenticationSchemes.IsEmpty );

    /// <summary>A GET whose answer is for the caller alone: the HTTP servers send <c>Cache-Control: private</c> unless something else set it.</summary>
    public bool IsPrivateGet => Verb == HttpVerb.Get && HasAccessRules;

    /// <summary>
    ///     The operation's description in the OpenAPI document: the request's remarks (or its <c>Description</c>), and the <c>[Obsolete]</c>
    ///     message of a deprecated request after them.
    /// </summary>
    public string? HttpDescription => IsDeprecated && DeprecationMessage is { Length: > 0 } message
        ? Description is { } description ? $"{description}\n\nDeprecated: {message}" : $"Deprecated: {message}"
        : Description;
}

/// <summary>A host whose operations are served over HTTP.</summary>
internal sealed record HttpHost : HostModel<HttpOperation>
{
    public HttpHost(HostModel shared, EquatableArray<HttpOperation> operations)
        : base(shared, operations) { }

    public required HostKind Kind { get; init; }
    public required string Group { get; init; }
    public required string RoutePrefix { get; init; }
    public required string? Version { get; init; }

    /// <summary>Whether Asp.Versioning reads the version from the query string, instead of it being in the path.</summary>
    public required bool VersionInQueryString { get; init; }

    /// <summary>Whether a controller has a base class, so the server adds none.</summary>
    public required bool DeclaresBaseType { get; init; }

    /// <summary>The template of a controller's own <c>[Route]</c>.</summary>
    public required string? DeclaredRoute { get; init; }

    public required bool DeclaresApiController { get; init; }

    /// <summary>Whether the project references what maps versions on this transport (Asp.Versioning).</summary>
    public required bool HasApiVersioning { get; init; }

    /// <summary>Whether the project references Microsoft.AspNetCore.OpenApi, so the endpoints get the transformers of their documents.</summary>
    public required bool HasOpenApi { get; init; }

    /// <summary>
    ///     The server references Asp.Versioning.Http: the generated endpoints write the version headers of a route whose version is in the path, and
    ///     the dates of a <c>[Deprecated]</c> request, themselves.
    /// </summary>
    public required bool WritesVersionHeaders { get; init; }

    /// <summary>
    ///     The project references Rocket.Surgery.LaunchPad.Validation.AspNetCore: a request whose response has no case for the failures of its rules
    ///     is answered with that package's problem details.
    /// </summary>
    public required bool AnswersThrownFailures { get; init; }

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
    public string Route(HttpOperation operation) => VersionSegment(operation) is not { } segment
        ? RouteText.Join(BaseRoute, operation.Route)
        : DeclaredRoute is { }
            ? RouteText.Join(segment, BaseRoute, operation.Route)
            : RouteText.Join(RoutePrefix, segment, Group, operation.Route);

    /// <summary>The <c>v2</c> segment an operation is mapped under, or null when its version (if any) isn't in the path.</summary>
    public string? VersionSegment(HttpOperation operation) =>
        VersionInQueryString || ( operation.Version ?? Version ) is not { Length: > 0 } version ? null : RouteText.VersionSegment(version);

    /// <summary>Whether the host's versions are read from the query string by Asp.Versioning, which the server references.</summary>
    public bool UsesAspVersioning => HasApiVersioning && VersionInQueryString;

    /// <summary>
    ///     The OpenAPI document that describes one of the host's operations: its audience, with the version after it when it has one
    ///     (<c>public-v2</c>, <c>internal</c>), whether the version is in the path or the query string.
    /// </summary>
    public string DocumentName(HttpOperation operation) => DocumentNames.For(operation.Audience, operation.Version ?? Version);

    /// <summary>
    ///     Whether an operation writes its API group's version headers and its version's sunset and deprecation policies itself: its version is
    ///     in the path, which Asp.Versioning doesn't map, and the server references Asp.Versioning.Http.
    /// </summary>
    public bool ReportsVersion(HttpOperation operation) => WritesVersionHeaders && VersionSegment(operation) is { };

    /// <summary>Whether an operation writes the dates of its <c>[Deprecated]</c> request, which needs Asp.Versioning.Http.</summary>
    public bool WritesDeprecation(HttpOperation operation) => WritesVersionHeaders && operation.DeprecatedOn is { };

    /// <summary>Whether any operation of the host is mapped under a version segment.</summary>
    public bool HasVersionSegments => Operations.Any(o => VersionSegment(o) is { });
}
