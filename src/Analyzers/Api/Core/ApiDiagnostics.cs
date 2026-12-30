using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>
///     Every diagnostic the API generators report. One table, shared by every generator package, so IDs never collide.
/// </summary>
internal static class ApiDiagnostics
{
    private const string Category = "LaunchPad.Api";

    public static DiagnosticDescriptor ResponseNotFound { get; } = Error(
        "LPAD1001",
        "Operation response could not be found",
        "{0} is not a {1} request: it implements neither IRequest<TResponse>, IRequest nor IStreamRequest<TItem>"
    );

    public static DiagnosticDescriptor NoMediatorProfile { get; } = Error(
        "LPAD1002",
        "No mediator",
        "Operation host {0} needs a mediator: {1}"
    );

    public static DiagnosticDescriptor RouteTokenWithoutMember { get; } = Error(
        "LPAD1003",
        "Route token has no matching member",
        "The route '{0}' of operation {1} has the token '{2}', but {3} has no member with that name"
    );

    public static DiagnosticDescriptor RouteMemberNotInRoute { get; } = Error(
        "LPAD1004",
        "Route member is not in the route",
        "{0}.{1} is marked [ApiRoute] but the route '{2}' has no '{{{3}}}' token"
    );

    public static DiagnosticDescriptor ComplexMemberNotBindable { get; } = Error(
        "LPAD1005",
        "Complex member bound from the route or query string",
        "{0}.{1} of type {2} cannot be bound from the {3}; use a body verb, [ApiBody] or [ApiIgnore]"
    );

    public static DiagnosticDescriptor RequestNotConstructible { get; } = Error(
        "LPAD1006",
        "Request cannot be constructed",
        "{0} cannot be built for {1}: member {2} is neither a constructor parameter nor settable"
    );

    public static DiagnosticDescriptor MemberNotParsable { get; } = Error(
        "LPAD1007",
        "Route or query member is not parsable",
        "{0}.{1} of type {2} is bound from the {3} but the type has no TryParse method and does not implement IParsable<T>"
    );

    public static DiagnosticDescriptor DuplicateRoute { get; } = Error(
        "LPAD1008",
        "Duplicate route",
        "{0} {1} is declared by both {2} and {3}"
    );

    public static DiagnosticDescriptor DuplicateGraphQLField { get; } = Error(
        "LPAD1009",
        "Duplicate GraphQL field",
        "The GraphQL field '{0}' is declared twice on {1}"
    );

    public static DiagnosticDescriptor HostMustBePartial { get; } = Error(
        "LPAD1010",
        "Operation host must be partial",
        "Operation host {0} must be {1}"
    );




    public static DiagnosticDescriptor GrpcSerialization { get; } = Warning(
        "LPAD1014",
        "gRPC type lacks serialization attributes",
        "{0} is sent over gRPC but has no [DataContract] or [ProtoContract] with ordered members"
    );

    public static DiagnosticDescriptor StreamOnGraphQL { get; } = Warning(
        "LPAD1015",
        "Stream operation on a GraphQL host",
        "{0} is a stream operation and is skipped on GraphQL host {1}"
    );


    public static DiagnosticDescriptor FeatureSkipped { get; } = Info(
        "LPAD1016",
        "Feature skipped",
        "{0} is skipped on {1}: {2}"
    );

    public static DiagnosticDescriptor HostTransportUnknown { get; } = Error(
        "LPAD1017",
        "Operation host transport cannot be inferred",
        "The transport of operation host {0} cannot be inferred: {1}. A host is a ControllerBase subclass or [ExtendObjectType] type, or is named *Controller, *Endpoints/*Api (static), *Service or *Queries/*Mutations."
    );


    public static DiagnosticDescriptor WrongGraphQLHostKind { get; } = Error(
        "LPAD1019",
        "Operation is on the wrong GraphQL host kind",
        "{0} is a GraphQL {1} but {2} is a {3} host"
    );

    public static DiagnosticDescriptor InputWithoutCreate { get; } = Error(
        "LPAD1020",
        "Input type has no Create method",
        "Input type {0} needs a public parameterless Create() method returning {1}"
    );

    public static DiagnosticDescriptor HostSettingNotApplicable { get; } = Warning(
        "LPAD1021",
        "Operation host setting does not apply",
        "[OperationHost({0})] has no effect on {1}, which is a {2} host"
    );


    public static DiagnosticDescriptor CreatedLocationInvalid { get; } = Warning(
        "LPAD1023",
        "A created resource or accepted work has no Location",
        "{0} answers {1} without a Location: {2}"
    );

    public static DiagnosticDescriptor VersionNotMapped { get; } = Warning(
        "LPAD1024",
        "API version is not mapped",
        "{0} has API version {1}, but Asp.Versioning isn't referenced, so the server doesn't map it; reference Asp.Versioning.Http for Minimal API hosts or Asp.Versioning.Mvc for controllers"
    );

    public static DiagnosticDescriptor PatchHandlerWithoutSender { get; } = Error(
        "LPAD1025",
        "Patch handler has no mediator sender",
        "{0} implements GetRequest for the patch operation {1}, but has no constructor parameter, field or property of type {2} to send the patched request through"
    );

    public static DiagnosticDescriptor PatchHandlerNotPartial { get; } = Error(
        "LPAD1026",
        "Patch handler is in a type that is not partial",
        "HandlePatch of {0} is generated, so {1} must be partial"
    );

    public static DiagnosticDescriptor PatchHandlerNotAsync { get; } = Error(
        "LPAD1027",
        "GetRequest does not return a task of the request",
        "HandlePatch of {0} cannot be generated: GetRequest returns {1}, not a Task<{2}> or ValueTask<{2}>"
    );

    public static DiagnosticDescriptor UnionCaseWithoutStatus { get; } = Error(
        "LPAD1028",
        "Union error case has no status",
        "{1}, which {2} returns, has {0} besides its value case, but {0} has no status: its name starts or ends with none of {3}, and it has no [ApiError(statusCode)]"
    );

    public static DiagnosticDescriptor PatchHandlerNotSupported { get; } = Error(
        "LPAD1029",
        "Patched request is not a mediator request",
        "{0} implements GetRequest for the patch operation {1}, but {2} is not a {3} request with a response, so the patched request cannot be sent; implement the handler yourself, applying the patch with ApplyChanges"
    );

    public static DiagnosticDescriptor ValidatedRequestWithoutCase { get; } = Error(
        "LPAD1045",
        "Validated request cannot answer a validation failure",
        "{0} is validated, but its response {1} cannot carry the failures: make it a union with an UnprocessableEntity case, or remove the rules"
    );

    public static DiagnosticDescriptor EntityTagTypeNotSupported { get; } = Error(
        "LPAD1046",
        "Entity tag member has a type that cannot be an entity tag",
        "{0}.{1} is marked [{2}], but its type {3} cannot be an entity tag: an entity tag member is a string, a byte[] (sent as base 64) or a type that implements both ISpanParsable<T> and ISpanFormattable"
    );

    public static DiagnosticDescriptor StartsAndCreates { get; } = Error(
        "LPAD1047",
        "Response both starts work and creates a resource",
        "{0} is marked both [Starts] and [Creates]: a response either identifies a resource that exists now (201 Created) or work that finishes later (202 Accepted), so keep one"
    );

    public static DiagnosticDescriptor RetryAfterNotSeconds { get; } = Error(
        "LPAD1048",
        "Retry-After member is not a number of seconds",
        "{0}.{1} is marked [RetryAfter], but it is a {2}: Retry-After is a number of seconds, so declare the member as a whole number of seconds (int or long) or a TimeSpan"
    );

    public static DiagnosticDescriptor PatchEntityTagWithoutTarget { get; } = Error(
        "LPAD1050",
        "Patch request's entity tag has nowhere to go",
        "{0}.{1} is marked [IfMatch], but {2}, the request it patches, has no [IfMatch] member of type {3} that HandlePatch can set; add one, so the patched request's handler checks the entity tag"
    );

    public static DiagnosticDescriptor IdempotencyKeyNotString { get; } = Error(
        "LPAD1049",
        "Idempotency key member is not a string",
        "{0}.{1} is marked [IdempotencyKey], but it is a {2}: an idempotency key is the opaque string the caller sends, so declare the member as a string"
    );

    public static DiagnosticDescriptor IdempotentRequestWithoutCases { get; } = Error(
        "LPAD1051",
        "Request with an idempotency key cannot answer a misused key",
        "{0} has an idempotency key, but its response {1} cannot answer a key sent again with a different request (UnprocessableEntity) or a key whose first request is still running (Conflict): make it a union with both cases, or with a Problem case"
    );

    // LPAD1030 and up: JSON metadata.
    public static DiagnosticDescriptor JsonMetadataMissing { get; } = Warning(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is read or written as JSON by {1}.{2}, but no JsonSerializerContext in this project or its references declares it, so the endpoint can't serialize it; add [JsonSerializable(typeof({0}))] to a context (a nested type needs a TypeInfoPropertyName) and chain the context with AddJsonTypeInfoResolver or ConfigureHttpJsonOptions"
    );

    // The LPAD1030 of hand-written endpoints.
    public static DiagnosticDescriptor EndpointJsonMetadataMissing { get; } = Warning(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is read or written as JSON by the endpoint {1}, but no JsonSerializerContext in this project or its references declares it, so {2}; {3}"
    );

    public static DiagnosticDescriptor EndpointFormMetadataMissing { get; } = Warning(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is read from a form by the endpoint {1}, but no JsonSerializerContext in this project or its references declares it, so {2}; {3}"
    );

    // Declaring a stream wouldn't help, so this one has no code fix.
    public static DiagnosticDescriptor EndpointReturnsStream { get; } = Warning(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is returned by the handler of the endpoint {1}, which ASP.NET Core writes as JSON, and a stream can't be; return TypedResults.Stream or TypedResults.File"
    );

    // LPAD1040 and up: proto-first gRPC hosts.
    public static DiagnosticDescriptor RpcNotFound { get; } = Error(
        "LPAD1040",
        "Operation matches no rpc",
        "{0} lists operation {1}, but its service base {2} has no rpc named {1}; rename the rpc in the .proto, or name the operation after the rpc with [Operation<T>(Name = \"...\")]"
    );

    public static DiagnosticDescriptor MappingNotReferenced { get; } = Error(
        "LPAD1041",
        "ZeroAlloc.Mapping is not referenced",
        "Proto-first gRPC host {0} maps its proto messages with ZeroAlloc.Mapping, which this project doesn't reference; add a PackageReference to ZeroAlloc.Mapping"
    );

    public static DiagnosticDescriptor RpcKindMismatch { get; } = Error(
        "LPAD1042",
        "Operation does not fit its rpc",
        "{0} is a {1} operation, but rpc {2} of {3} is {4}; a unary or void operation needs a unary rpc, a stream operation a server streaming rpc"
    );

    public static DiagnosticDescriptor MappingNotDeclared { get; } = Error(
        "LPAD1043",
        "Proto message mapping is not declared",
        "Operation {0} of {1} needs a mapping from {2} to {3}; declare [Map<{2}, {3}>] (or [ReverseMap]) on a static partial class in this project, and ZeroAlloc.Mapping writes it"
    );

    public static DiagnosticDescriptor MappingNotInPlace { get; } = Error(
        "LPAD1044",
        "Proto message mapping does not set its properties",
        "{0} maps {1} to the proto message {2}, but ZeroAlloc.Mapping's constructor form only fills constructor parameters, and a proto message has none; declare the update-in-place form, public static partial void Map({1} src, {2} existingDst);, on {0}"
    );

    // LPAD1052 and up: dated deprecation.
    public static DiagnosticDescriptor DeprecatedWithoutObsolete { get; } = Error(
        "LPAD1052",
        "[Deprecated] request is not [Obsolete]",
        "{0} has [Deprecated] but is not [Obsolete]; mark it [Obsolete] too, which deprecates its operation in every contract"
    );

    public static DiagnosticDescriptor DeprecatedDatesInvalid { get; } = Error(
        "LPAD1053",
        "[Deprecated] dates are not valid",
        "The [Deprecated] of {0} is not valid: {1}; each date is a day, yyyy-MM-dd, and the sunset may not come before the deprecation"
    );

    public static DiagnosticDescriptor DeprecatedWithoutVersioning { get; } = Warning(
        "LPAD1054",
        "[Deprecated] has no effect without Asp.Versioning",
        "{0} lists {1}, whose request is [Deprecated], but the server doesn't reference Asp.Versioning.Http, so its Deprecation, Sunset and Link headers aren't sent; add a PackageReference to Asp.Versioning.Http"
    );

    // The LPAD1030 of hand-written controllers.
    public static DiagnosticDescriptor ControllerJsonMetadataMissing { get; } = Warning(
        "LPAD1055",
        "JSON type of a controller action has no source generated metadata",
        "{0} is read or written by the controller action {1}.{2}, but no JsonSerializerContext in this project or its references declares it, so an OpenAPI document that lists the action can't be written and answers 500; add [JsonSerializable(typeof({0}))] to a context (a nested type needs a TypeInfoPropertyName) and chain the context with AddJsonTypeInfoResolver or ConfigureHttpJsonOptions"
    );

    // LPAD1056 and up: authorization a host can't enforce, and an address that can't be read. The operation (every operation of the host, where
    // it is the host's own attribute or setting) is left out of the generated server as well, so it is never served without the authorization
    // or at another address than it asks for, even where the error is turned off.
    public static DiagnosticDescriptor AuthorizationNotEnforceable { get; } = Error(
        "LPAD1056",
        "Authorization setting cannot be enforced by the transport",
        "{0} sets {1}, which {2} can't enforce, as it is a {3} host: a GraphQL request is authenticated once, before any of its fields. Authenticate the GraphQL endpoint with the schemes (MapGraphQL().RequireAuthorization(...)) and authorize the operation with Policy or Roles"
    );

    public static DiagnosticDescriptor AllowAnonymousWithAuthorization { get; } = Error(
        "LPAD1057",
        "Operation both allows anonymous callers and asks for authorization",
        "{0} sets {1} on {2}, {3}; keep one of them, as AllowAnonymous turns every other authorization setting off"
    );

    public static DiagnosticDescriptor HostAuthorizationIgnored { get; } = Error(
        "LPAD1058",
        "Attribute on an operation host has no effect",
        "[{0}] on {1} has no effect, as {2}; {3}"
    );

    public static DiagnosticDescriptor SettingNotReadable { get; } = Error(
        "LPAD1059",
        "Operation setting can't be read or names nothing",
        "{0} sets {1} on {2}, but {3}"
    );

    public static DiagnosticDescriptor AllowAnonymousWithAccessRule { get; } = Error(
        "LPAD1060",
        "Operation allows anonymous callers but its request has an access rule",
        "{0} {1}, but its request has the access rule [{2}]; remove what allows anonymous callers, or replace the rules of the request with [AllowAnonymousRequest]"
    );

    public static IReadOnlyList<DiagnosticDescriptor> All { get; } =
    [
        ResponseNotFound, NoMediatorProfile, RouteTokenWithoutMember, RouteMemberNotInRoute, ComplexMemberNotBindable, RequestNotConstructible,
        MemberNotParsable, DuplicateRoute, DuplicateGraphQLField, HostMustBePartial, GrpcSerialization, StreamOnGraphQL, FeatureSkipped, HostTransportUnknown, WrongGraphQLHostKind, InputWithoutCreate, HostSettingNotApplicable, CreatedLocationInvalid, VersionNotMapped,
        PatchHandlerWithoutSender, PatchHandlerNotPartial, PatchHandlerNotAsync, UnionCaseWithoutStatus, PatchHandlerNotSupported, ValidatedRequestWithoutCase, EntityTagTypeNotSupported, StartsAndCreates, RetryAfterNotSeconds, PatchEntityTagWithoutTarget, IdempotencyKeyNotString, IdempotentRequestWithoutCases,
        JsonMetadataMissing, RpcNotFound, MappingNotReferenced, RpcKindMismatch, MappingNotDeclared, MappingNotInPlace,
        DeprecatedWithoutObsolete, DeprecatedDatesInvalid, DeprecatedWithoutVersioning, ControllerJsonMetadataMissing,
        AuthorizationNotEnforceable, AllowAnonymousWithAuthorization, HostAuthorizationIgnored, SettingNotReadable, AllowAnonymousWithAccessRule,
    ];

    public static DiagnosticDescriptor Find(string id) => All.First(d => d.Id == id);

    private static DiagnosticDescriptor Error(string id, string title, string message) => new(id, title, message, Category, DiagnosticSeverity.Error, true);

    private static DiagnosticDescriptor Warning(string id, string title, string message) => new(id, title, message, Category, DiagnosticSeverity.Warning, true);

    private static DiagnosticDescriptor Info(string id, string title, string message) => new(id, title, message, Category, DiagnosticSeverity.Info, true);
}
