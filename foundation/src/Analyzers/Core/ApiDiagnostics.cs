using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>
///     Every diagnostic the API generators report. One table, shared by every generator package, so IDs never collide.
/// </summary>
internal static class ApiDiagnostics
{
    private const string Category = "LaunchPad.Api";

    public static readonly DiagnosticDescriptor ResponseNotFound = new(
        "LPAD1001",
        "Operation response could not be found",
        "{0} is not a {1} request: it implements neither IRequest<TResponse>, IRequest nor IStreamRequest<TItem>",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1001")
    );

    public static readonly DiagnosticDescriptor NoMediator = new(
        "LPAD1002",
        "No mediator",
        "Operation host {0} needs a mediator: {1}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1002")
    );

    public static readonly DiagnosticDescriptor RouteTokenWithoutMember = new(
        "LPAD1003",
        "Route token has no matching member",
        "The route '{0}' of operation {1} has the token '{2}', but {3} has no member with that name",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1003")
    );

    public static readonly DiagnosticDescriptor RouteMemberNotInRoute = new(
        "LPAD1004",
        "Route member is not in the route",
        "{0}.{1} is marked [ApiRoute] but the route '{2}' has no '{{{3}}}' token",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1004")
    );

    public static readonly DiagnosticDescriptor ComplexMemberNotBindable = new(
        "LPAD1005",
        "Complex member bound from the route or query string",
        "{0}.{1} of type {2} cannot be bound from the {3}; use a body verb, [ApiBody] or [ApiIgnore]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1005")
    );

    public static readonly DiagnosticDescriptor RequestNotConstructible = new(
        "LPAD1006",
        "Request cannot be constructed",
        "{0} cannot be built for {1}: the server can't set its member {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1006")
    );

    public static readonly DiagnosticDescriptor MemberNotParsable = new(
        "LPAD1007",
        "Route or query member is not parsable",
        "{0}.{1} of type {2} is bound from the {3} but the type has no TryParse method and does not implement IParsable<T>",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1007")
    );

    public static readonly DiagnosticDescriptor DuplicateRoute = new(
        "LPAD1008",
        "Duplicate route",
        "{0} {1} is declared by both {2} and {3}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1008")
    );

    public static readonly DiagnosticDescriptor DuplicateGraphQLField = new(
        "LPAD1009",
        "Duplicate GraphQL field",
        "The GraphQL field '{0}' is declared twice on {1}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1009")
    );

    public static readonly DiagnosticDescriptor HostMustBePartial = new(
        "LPAD1010",
        "Operation host must be partial",
        "Operation host {0} must be {1}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1010")
    );

    public static readonly DiagnosticDescriptor GrpcSerialization = new(
        "LPAD1014",
        "gRPC type lacks serialization attributes",
        "{0} is sent over gRPC but has no [DataContract] or [ProtoContract] with ordered members",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1014")
    );

    public static readonly DiagnosticDescriptor StreamOnGraphQL = new(
        "LPAD1015",
        "Stream operation on a GraphQL host",
        "{0} is a stream operation and is skipped on GraphQL host {1}",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1015")
    );

    public static readonly DiagnosticDescriptor HostTransportUnknown = new(
        "LPAD1017",
        "Operation host transport cannot be inferred",
        "The transport of operation host {0} cannot be inferred: {1}. A host is a ControllerBase subclass or [ExtendObjectType] type, or is named *Controller, *Endpoints/*Api (static), *Service or *Queries/*Mutations.",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1017")
    );

    public static readonly DiagnosticDescriptor WrongGraphQLHostKind = new(
        "LPAD1019",
        "Operation is on the wrong GraphQL host kind",
        "{0} is a GraphQL {1} but {2} is a {3} host",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1019")
    );

    public static readonly DiagnosticDescriptor InputWithoutCreate = new(
        "LPAD1020",
        "Input type has no Create method",
        "Input type {0} needs a public parameterless Create() method returning {1}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1020")
    );

    public static readonly DiagnosticDescriptor HostSettingNotApplicable = new(
        "LPAD1021",
        "Setting has no effect on the transport of its host",
        "{0} of [{1}] has no effect on {2}, which is a {3} host: {4}",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1021")
    );

    public static readonly DiagnosticDescriptor CreatedLocationInvalid = new(
        "LPAD1023",
        "A created resource or accepted work has no Location",
        "{0} answers {1} without a Location: {2}",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1023")
    );

    public static readonly DiagnosticDescriptor VersionNotMapped = new(
        "LPAD1024",
        "API version is not mapped",
        "{0} has API version {1}, but Asp.Versioning isn't referenced, so the server doesn't map it; reference Asp.Versioning.Http for Minimal API hosts or Asp.Versioning.Mvc for controllers",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1024")
    );

    public static readonly DiagnosticDescriptor PatchHandlerWithoutSender = new(
        "LPAD1025",
        "Patch handler has no mediator sender",
        "{0} implements GetRequest for the patch operation {1}, but has no constructor parameter, field or property of type {2} to send the patched request through",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1025")
    );

    public static readonly DiagnosticDescriptor PatchHandlerNotPartial = new(
        "LPAD1026",
        "Patch handler is in a type that is not partial",
        "HandlePatch of {0} is generated, so {1} must be partial",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1026")
    );

    public static readonly DiagnosticDescriptor PatchHandlerNotAsync = new(
        "LPAD1027",
        "GetRequest does not return a task of the request",
        "HandlePatch of {0} cannot be generated: GetRequest returns {1}, not a Task<{2}> or ValueTask<{2}>",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1027")
    );

    public static readonly DiagnosticDescriptor UnionCaseWithoutStatus = new(
        "LPAD1028",
        "Union error case has no status",
        "{1}, which {2} returns, has {0} besides its value case, but {0} has no status: its name starts or ends with none of {3}, and it has no [ApiError(statusCode)]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1028")
    );

    public static readonly DiagnosticDescriptor PatchHandlerNotSupported = new(
        "LPAD1029",
        "Patched request is not a mediator request",
        "{0} implements GetRequest for the patch operation {1}, but {2} is not a {3} request with a response, so the patched request cannot be sent; implement the handler yourself, applying the patch with ApplyChanges",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1029")
    );

    public static readonly DiagnosticDescriptor ValidatedRequestWithoutCase = new(
        "LPAD1045",
        "Validated request cannot answer a validation failure",
        "{0} is validated, but its response {1} cannot carry the failures: make it a union with an UnprocessableEntity case, or remove the rules",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1045")
    );

    public static readonly DiagnosticDescriptor EntityTagTypeNotSupported = new(
        "LPAD1046",
        "Entity tag member has a type that cannot be an entity tag",
        "{0}.{1} is marked [{2}], but its type {3} cannot be an entity tag: an entity tag member is a string, a byte[] (sent as base 64) or a type that implements both ISpanParsable<T> and ISpanFormattable, and an [IfMatch] member may be a list or an array of one of these",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1046")
    );

    public static readonly DiagnosticDescriptor StartsAndCreates = new(
        "LPAD1047",
        "Response both starts work and creates a resource",
        "{0} is marked both [Starts] and [Creates]: a response either identifies a resource that exists now (201 Created) or work that finishes later (202 Accepted), so keep one",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1047")
    );

    public static readonly DiagnosticDescriptor RetryAfterNotSeconds = new(
        "LPAD1048",
        "Retry-After member is not a number of seconds",
        "{0}.{1} is marked [RetryAfter], but it is a {2}: Retry-After is a number of seconds, so declare the member as a whole number of seconds (int or long) or a TimeSpan",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1048")
    );

    public static readonly DiagnosticDescriptor PatchEntityTagWithoutTarget = new(
        "LPAD1050",
        "Patch request's entity tag has nowhere to go",
        "{0}.{1} is marked [IfMatch], but {2}, the request it patches, has no [IfMatch] member of type {3} that HandlePatch can set; add one, so the patched request's handler checks the entity tag",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1050")
    );

    public static readonly DiagnosticDescriptor IdempotencyKeyNotSettable = new(
        "LPAD1049",
        "Idempotency key is not a public property",
        "{0} implements IIdempotent.IdempotencyKey, but not with a public property that can be set: the servers fill the key from what the caller sends, so declare 'public IdempotencyKey? IdempotencyKey {{ get; init; }}', or make the request partial and declare none",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1049")
    );

    public static readonly DiagnosticDescriptor IdempotentRequestWithoutCases = new(
        "LPAD1051",
        "Response of a request with an idempotency key cannot answer a misused key",
        "{1} is the response of {0}, which has an idempotency key, but it cannot answer a key sent again with a different request (UnprocessableEntity) or a key whose first request is still running (Conflict): make it a union with both cases",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1051")
    );

    // LPAD1030 and up: JSON metadata.
    public static readonly DiagnosticDescriptor JsonMetadataMissing = new(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is read or written as JSON by {1}.{2}, but no JsonSerializerContext in this project or its references declares it, so the endpoint can't serialize it; add [JsonSerializable(typeof({0}))] to a context (a nested type needs a TypeInfoPropertyName) and chain the context with AddJsonTypeInfoResolver or ConfigureHttpJsonOptions",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1030")
    );

    // The LPAD1030 of hand-written endpoints.
    public static readonly DiagnosticDescriptor EndpointJsonMetadataMissing = new(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is read or written as JSON by the endpoint {1}, but no JsonSerializerContext in this project or its references declares it, so {2}; {3}",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1030")
    );

    public static readonly DiagnosticDescriptor EndpointFormMetadataMissing = new(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is read from a form by the endpoint {1}, but no JsonSerializerContext in this project or its references declares it, so {2}; {3}",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1030")
    );

    // Declaring a stream wouldn't help, so this one has no code fix.
    public static readonly DiagnosticDescriptor EndpointReturnsStream = new(
        "LPAD1030",
        "JSON type has no source generated metadata",
        "{0} is returned by the handler of the endpoint {1}, which ASP.NET Core writes as JSON, and a stream can't be; return TypedResults.Stream or TypedResults.File",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1030")
    );

    // LPAD1040 and up: proto-first gRPC hosts.
    public static readonly DiagnosticDescriptor RpcNotFound = new(
        "LPAD1040",
        "Operation matches no rpc",
        "{0} lists operation {1}, but its service base {2} has no rpc named {1}; rename the rpc in the .proto, or name the operation after the rpc with [Operation<T>(Name = \"...\")]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1040")
    );

    public static readonly DiagnosticDescriptor MappingNotReferenced = new(
        "LPAD1041",
        "ZeroAlloc.Mapping is not referenced",
        "Proto-first gRPC host {0} maps its proto messages with ZeroAlloc.Mapping, which this project doesn't reference; add a PackageReference to ZeroAlloc.Mapping",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1041")
    );

    public static readonly DiagnosticDescriptor RpcKindMismatch = new(
        "LPAD1042",
        "Operation does not fit its rpc",
        "{0} is a {1} operation, but rpc {2} of {3} is {4}; a unary or void operation needs a unary rpc, a stream operation a server streaming rpc",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1042")
    );

    public static readonly DiagnosticDescriptor MappingNotDeclared = new(
        "LPAD1043",
        "Proto message mapping is not declared",
        "Operation {0} of {1} needs a mapping from {2} to {3}; declare [Map<{2}, {3}>] (or [ReverseMap]) on a static partial class in this project, and ZeroAlloc.Mapping writes it",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1043")
    );

    public static readonly DiagnosticDescriptor MappingNotInPlace = new(
        "LPAD1044",
        "Proto message mapping does not set its properties",
        "{0} maps {1} to the proto message {2}, but ZeroAlloc.Mapping's constructor form only fills constructor parameters, and a proto message has none; declare the update-in-place form, public static partial void Map({1} src, {2} existingDst);, on {0}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1044")
    );

    // LPAD1052 and up: dated deprecation.
    public static readonly DiagnosticDescriptor DeprecatedWithoutObsolete = new(
        "LPAD1052",
        "[Deprecated] request is not [Obsolete]",
        "{0} has [Deprecated] but is not [Obsolete]; mark it [Obsolete] too, which deprecates its operation in every contract",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1052")
    );

    public static readonly DiagnosticDescriptor DeprecatedDatesInvalid = new(
        "LPAD1053",
        "[Deprecated] dates are not valid",
        "The [Deprecated] of {0} is not valid: {1}; each date is a day, yyyy-MM-dd, and the sunset may not come before the deprecation",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1053")
    );

    public static readonly DiagnosticDescriptor DeprecatedWithoutVersioning = new(
        "LPAD1054",
        "[Deprecated] has no effect without Asp.Versioning",
        "{0} lists {1}, whose request is [Deprecated], but the server doesn't reference Asp.Versioning.Http, so its Deprecation, Sunset and Link headers aren't sent; add a PackageReference to Asp.Versioning.Http",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1054")
    );

    // The LPAD1030 of hand-written controllers.
    public static readonly DiagnosticDescriptor ControllerJsonMetadataMissing = new(
        "LPAD1055",
        "JSON type of a controller action has no source generated metadata",
        "{0} is read or written by the controller action {1}.{2}, but no JsonSerializerContext in this project or its references declares it, so an OpenAPI document that lists the action can't be written and answers 500; add [JsonSerializable(typeof({0}))] to a context (a nested type needs a TypeInfoPropertyName) and chain the context with AddJsonTypeInfoResolver or ConfigureHttpJsonOptions",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1055")
    );

    // LPAD1056 and up: authorization a host can't enforce, and an address that can't be read. The operation (every operation of the host, where
    // it is the host's own attribute or setting) is left out of the generated server as well, so it is never served without the authorization
    // or at another address than it asks for, even where the error is turned off.
    public static readonly DiagnosticDescriptor AuthorizationNotEnforceable = new(
        "LPAD1056",
        "Authorization setting cannot be enforced by the transport",
        "{0} sets {1}, which {2} can't enforce, as it is a {3} host: a GraphQL request is authenticated once, before any of its fields; authenticate the GraphQL endpoint with the schemes (MapGraphQL().RequireAuthorization(...)) and authorize the operation with Policy or Roles",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1056")
    );

    public static readonly DiagnosticDescriptor AllowAnonymousWithAuthorization = new(
        "LPAD1057",
        "Operation both allows anonymous callers and asks for authorization",
        "{0} sets {1} on {2}, {3}; keep one of them, as AllowAnonymous turns every other authorization setting off",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1057")
    );

    public static readonly DiagnosticDescriptor HostAuthorizationIgnored = new(
        "LPAD1058",
        "Attribute on an operation host has no effect",
        "[{0}] on {1} has no effect, as {2}; {3}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1058")
    );

    public static readonly DiagnosticDescriptor SettingNotReadable = new(
        "LPAD1059",
        "Operation setting can't be read or names nothing",
        "{0} sets {1} on {2}, but {3}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1059")
    );

    public static readonly DiagnosticDescriptor AllowAnonymousWithAccessRule = new(
        "LPAD1060",
        "Operation allows anonymous callers but its request has an access rule",
        "{0} {1}, but its request has the access rule [{2}]; remove what allows anonymous callers, or replace the rules of the request with [AllowAnonymousRequest]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1060")
    );

    public static readonly DiagnosticDescriptor LibraryWithoutOpenApi = new(
        "LPAD1061",
        "Operations of a library are in no OpenAPI document",
        "No OpenAPI document will describe the operations of {0}, as {1} doesn't reference OpenAPI; add a PackageReference to Rocket.Surgery.LaunchPad.OpenApi, or set LaunchPadEnableOpenApi to false in {1} if that is intended",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1061")
    );

    public static readonly DiagnosticDescriptor FilledMemberInsideRequest = new(
        "LPAD1062",
        "Member the server fills is not one of the request's own",
        "{1}.{2} is marked [{3}] but {0} gets {1} inside its request, where the server fills nothing; mark a member of the request itself, or give {0} a type without {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1062")
    );

    public static readonly DiagnosticDescriptor FilledMemberNotPublic = new(
        "LPAD1063",
        "Member the server fills is not public",
        "{0}.{1} is marked [{2}] and the server can only fill a public property with a getter; make it one, or remove the attribute",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1063")
    );

    public static readonly DiagnosticDescriptor FilledMemberWithoutDefault = new(
        "LPAD1064",
        "Default of a member the server fills is not known",
        "{0}.{1} is marked [ApiIgnore], but the server can't tell what its default is for {2}: {3}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1064")
    );

    public static readonly DiagnosticDescriptor FilledMemberSetUnseen = new(
        "LPAD1065",
        "Member the server fills can be set in a way no server sees",
        "The server fills {0}.{1}, but {2} can be set by a serializer through something that isn't public, which a server in another project can't see; make that public, give a constructor's parameter another name, or remove what isn't public",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD1065")
    );
}
