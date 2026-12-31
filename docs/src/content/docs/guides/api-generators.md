---
title: API Generators
description: Expose Keryx requests as Minimal API, MVC, gRPC and GraphQL endpoints, and generate clients from their specs.
---

LaunchPad's API generators turn mediator requests into a server. The mediator, the library that dispatches a request to its handler, is
[Keryx](https://github.com/RocketSurgeonsGuild/Keryx). You list the requests an **operation host** exposes, and the generator writes the
endpoints, each of which sends its request through Keryx's `ISender`. Clients are generated the usual way, from what the server describes:
its OpenAPI document, its GraphQL schema or its `.proto`.

```mermaid
flowchart LR
  subgraph Server application
    A[generated endpoint] --> B["sender.Send(request)"] --> C[your handler]
  end
  A -. describes .-> D["OpenAPI document · GraphQL schema · .proto"]
  D --> E["generated client (Kiota, Refitter, StrawberryShake, Grpc.Tools, …)"]
  E -- "GET /api/rockets/{id}" --> A
```

Keryx is the only mediator the generators work with ([ADR-0012](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0012-keryx-is-the-mediator.md));
see [The mediator](#the-mediator). They are incremental source generators: nothing is found by reflection or by scanning assemblies, and
the generated Minimal API endpoints are native AOT safe.

This page covers the Minimal API, MVC controller, gRPC (code-first and proto-first) and GraphQL (mutations) servers, and generating clients for them.

## Packages

The generators ship in `Rocket.Surgery.LaunchPad.Foundation`, next to LaunchPad's other source generators, so a project that references
Foundation has them: the attributes (`[ApiOperation]`, `[Operation<T>]`, …), host checks, code fixes, and the generators for Minimal API
(`*Endpoints`), MVC (`*Controller`), gRPC (`*Service`) and GraphQL (`*Mutations`). Reference Foundation from the servers and from contracts
that customise their operations.

The attributes are generated into each project that uses them, as `internal` types, so nothing reaches your runtime dependencies. One
generator per transport runs in every project that references Foundation, and each writes code only for the hosts of its kind, using that
transport's library (ASP.NET Core, protobuf-net.Grpc or HotChocolate). Why they share Foundation's analyzer is recorded in
[ADR 0004](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0004-one-generator-assembly.md).

## Quick start

**Contracts**: Keryx requests (`using Keryx;`), each with its handler beside it. Nothing else is required: XML documentation becomes the
OpenAPI summary, `[ApiOperation]` adds metadata to the operation, and `[Creates]` marks a response that identifies a new resource.

```csharp
namespace Rockets.Contracts;

public static partial class GetRocket
{
    /// <summary>Load a rocket.</summary>
    public sealed record Request(Guid Id) : IRequest<RocketModel?>;

    public sealed partial class GetRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<RocketModel?> Handle(Request request, CancellationToken cancellationToken) => /* ... */;
    }
}

public static partial class CreateRocket
{
    public sealed record Request(string Name) : IRequest<Response>;

    [Creates(typeof(GetRocket.Request))]   // answers 201 with a Location for GetRocket
    public sealed record Response(Guid Id);

    public sealed partial class CreateRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Response> Handle(Request request, CancellationToken cancellationToken) => /* ... */;
    }
}
```

A handler is a `private` method named `Handle` on a `partial` class, in the same assembly as its request; [The mediator](#the-mediator)
has the rules.

**Server**: a `static partial` class named `*Endpoints`, one attribute per operation.

```csharp
[Operation<GetRocket.Request>]
[Operation<ListRockets.Request>]
[Operation<CreateRocket.Request>]
[Operation<EditRocket.Request>]
[Operation<DeleteRocket.Request>]
public static partial class RocketsEndpoints;

// Program.cs
builder.Services.AddOpenApi();
app.MapOpenApi();            // /openapi/internal.json, the document of the operations' audience, for the clients
app.MapRocketsEndpoints();   // returns the RouteGroupBuilder for /api/rockets
```

**Client**: generated from the server's OpenAPI document by the tool of your choice. See [Generating clients](#generating-clients).

## Operation hosts

An operation host is a top-level `partial` type. The generator writes complete members into it, with signatures it chooses. A host lists
every operation it exposes, so nothing becomes public by accident ([ADR-0003](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0003-explicit-operation-hosts.md)).

The transport comes from the host itself; the first rule that matches wins:

| The host…                                      | Transport                |
| ---------------------------------------------- | ------------------------ |
| derives a Grpc.Tools service base              | proto-first gRPC server  |
| derives from `ControllerBase`                  | MVC controller           |
| has `[ExtendObjectType(Query)]` / `(Mutation)` | GraphQL query / mutation |
| is named `*Controller`                         | MVC controller           |
| is named `*Endpoints` or `*Api`                | Minimal API              |
| is named `*Service`                            | gRPC server              |
| is named `*Queries` / `*Mutations`             | GraphQL                  |

A host that matches nothing, or whose transport's library isn't referenced, is LPAD1017. A Minimal API host must be `static partial` and
any other host `partial`; LPAD1010 has a code fix that adds the modifiers.

### Names, groups and routes

- The **operation name** comes from the request: `GetRocket.Request` and `GetRocketRequest` are both `GetRocket`. A nested type named only by
  a verb takes its container's noun: `EditRocket.PatchRequest` is `PatchRocket`. The name is the endpoint name and OpenAPI operation id, the
  gRPC method and (camelCased) the GraphQL field, so it's also the method name in generated clients.
- The **group** is the host name without its suffix, in kebab-case: `RocketsEndpoints` and `RocketsService` are both `rockets`. Set
  `[OperationHost(Group = "...")]` to choose another.
- The **route** is `RoutePrefix / group / path`, or `RoutePrefix / v{version} / group / path` for an operation with an
  [API version](#api-versions). The prefix defaults to `api`. The path is REST style: the verb prefix and the group noun are
  dropped from the operation name, and `{id}` comes first when the request has an `Id`. Tokens get the constraint of their member's
  type (`{id:guid}` for a `Guid`, or for a [strong ID](../../concepts/domain-primitives/#strong-ids) or any other type whose `Value` is one); a
  `Route` you write is used as written.

| Operation (group `rockets`) | Verb and route                         | Success |
| --------------------------- | -------------------------------------- | ------- |
| `ListRockets`               | `GET /api/rockets`                     | 200     |
| `GetRocket`                 | `GET /api/rockets/{id}`                | 200     |
| `CreateRocket`              | `POST /api/rockets`                    | 201     |
| `EditRocket`                | `PUT /api/rockets/{id}`                | 200     |
| `PatchRocket`               | `PATCH /api/rockets/{id}`              | 200     |
| `DeleteRocket`              | `DELETE /api/rockets/{id}`             | 204     |
| `GetRocketLaunchRecords`    | `GET /api/rockets/{id}/launch-records` | 200     |

Verbs come from the name's prefix: `Get`/`Find`/`List`/`Search`… are GET, `Create`/`Add`/`New`… are POST (201), `Edit`/`Update`/`Save`… are
PUT, `Patch` is PATCH, `Delete`/`Remove`/`Cancel`… are DELETE (204), and anything else is POST. Two operations with the same verb and
route are LPAD1008.

A delete is idempotent, so a client that retries one, or deletes what is already gone, should get the same answer as the first time. The
samples' delete operations answer 204 when there is nothing to delete, and their responses have no `NotFound` case
(`union Result(NoContent, Forbidden, PreconditionFailed, UnprocessableEntity)`), so their OpenAPI documents list no 404, gRPC answers `OK`
and GraphQL `true`.

### Route style

This is advice. LaunchPad checks none of it and reports no diagnostic about the style of a route: a `Route`, `Group` or `RoutePrefix` you
write is used as written, and you decide what your API looks like.

| Advice                                | Good                               | Poor                                                  |
| ------------------------------------- | ---------------------------------- | ----------------------------------------------------- |
| Lowercase segments, words joined by - | `/api/rockets/{id}/launch-records` | `/api/Rockets/{id}/LaunchRecords`                     |
| Plural nouns for collections          | `GET /api/rockets`                 | `GET /api/rocket`                                     |
| No verbs; the HTTP verb is the action | `POST /api/rockets/{id}/launches`  | `POST /api/rockets/launch-rocket`                     |
| At most two levels of resources       | `GET /api/launches/{id}/telemetry` | `GET /api/rockets/{id}/launches/{launchId}/telemetry` |

The routes LaunchPad infers from operation names follow the same advice when the names and hosts do:

- Every inferred segment is kebab-cased, so it's lowercase: `GetRocketLaunchRecords` is `{id}/launch-records`. A `Group`, `RoutePrefix`
  or `Route` you write keeps its case.
- The group is the host's name, so a plural host gives a plural collection: `RocketsEndpoints` is `rockets`, `RocketEndpoints` is
  `rocket`. Name hosts after the collection, or set `Group`.
- A name that starts with a known verb (`Get`, `Create`, `Edit`, `Patch`, `Delete` and the others above) loses it, and the group noun
  after it, in singular or plural, so `GetRocket` and `ListRockets` are both under `/api/rockets`. A name with no known verb is a POST that
  keeps its whole name: `LaunchRocket` is `POST /api/rockets/launch-rocket`. Name the operation after what it creates (`CreateLaunch` on
  a `LaunchesEndpoints` host is `POST /api/launches`), or give it a route (`[Operation<LaunchRocket.Request>(Route = "{id}/launches")]`).
- An inferred route has one level of resources, or two when the rest of the name is a sub-collection (`GetRocketLaunchRecords`). A
  deeper route comes only from a `Route` you write; put the inner resource on its own host instead (`LaunchesEndpoints` for
  `/api/launches/{id}/telemetry`).

### Customising an operation

Named arguments on `[Operation<T>]` win over `[ApiOperation]` on the request, which wins over the rules above:

```csharp
[OperationHost(Group = "fleet", RoutePrefix = "ops")]
[Operation<SearchRockets.Request>(Policy = new[] { "rockets.read" }, Summary = "Search")]
[Operation<LaunchRocket.Request>(Route = "{id}/launch", Roles = new[] { "pilot" })]
public static partial class FleetEndpoints
{
    // Optional hooks, one per operation; unimplemented ones compile away.
    static partial void ConfigureSearchRockets(IEndpointConventionBuilder endpoint) => endpoint.CacheOutput();
}
```

| On `[Operation<T>]`                                          | Effect                                                                                      |
| ------------------------------------------------------------ | ------------------------------------------------------------------------------------------- |
| `Route`, `Verb`, `Name`                                      | Override the path, verb and endpoint name.                                                  |
| `Summary`, `Description`, `Tags`                             | OpenAPI metadata.                                                                           |
| `Policy`, `Roles`, `AuthenticationSchemes`, `AllowAnonymous` | Who may call the operation, on every transport (see [authorization](#authorization)).       |
| `Input`                                                      | Bind a transport-specific input type and convert it with its `Create()` (LPAD1020).         |
| `Version`                                                    | The API version of the operation, overriding the host's (see below).                        |
| `Audience`                                                   | Who the operation is for, which decides its OpenAPI document (see [audiences](#audiences)). |

`[Creates(typeof(TRequest))]` (or `[Creates<TRequest>]` where generic attributes are available) on a response type makes every operation that
returns it answer `201 Created`, with a `Location` header for `TRequest`'s GET operation, filled from the response's members
(`CreateRocket.Response.Id` → `{id}`). The target is looked for on the same host first, then on any other host of the same transport. When no
host exposes it, or a route value has no matching member, the operation still answers 201, without a `Location`, and LPAD1023 says why.
`[Starts<TRequest>]` does the same for work that finishes later, with 202 (see [long-running work](#long-running-work)).

Summaries and descriptions come from, in order: the operation's `Summary`/`Description`, `[ApiOperation]`, and the `<summary>`/`<remarks>` of
the request type or of the type that contains it (`GetRocket` for `GetRocket.Request`). For a request in a referenced project, the base
package's build targets hand that project's XML documentation file to the generators, so turn on `GenerateDocumentationFile` there. A
contracts package can be added with `<AdditionalFiles Include="path/to/Contracts.xml" LaunchPadApiDocumentation="true" />`.

### Authorization

An operation says who may call it with `Policy`, `Roles` and `AuthenticationSchemes`, or lets everyone in with `AllowAnonymous`:

```csharp
[Operation<GetRocket.Request>(AllowAnonymous = true)]
[Operation<EditRocket.Request>(Policy = ["rockets.write", "crew"])]                          // both policies
[Operation<LaunchRocket.Request>(Roles = ["pilot", "engineer"])]                             // either role
[Operation<ScrubLaunch.Request>(Policy = ["crew"], AuthenticationSchemes = ["Badge"])]       // the policy, for a caller the scheme knows
public partial class RocketsService;
```

An operation that sets none of them is open, unless the application says otherwise with a fallback policy or on what `Map{Host}()` returns.
A caller that is turned away never reaches the handler:

| Setting                 | Minimal API, controllers | gRPC (code-first and proto-first) | GraphQL                  |
| ----------------------- | ------------------------ | --------------------------------- | ------------------------ |
| `Policy`                | Enforced                 | Enforced                          | Enforced                 |
| `Roles`                 | Enforced                 | Enforced                          | Enforced                 |
| `AuthenticationSchemes` | Enforced                 | Enforced                          | LPAD1056                 |
| `AllowAnonymous`        | Enforced                 | Enforced                          | Enforced, for the field  |
| No caller               | 401                      | `Unauthenticated`                 | `AUTH_NOT_AUTHENTICATED` |
| A caller it doesn't let | 403                      | `PermissionDenied`                | `AUTH_NOT_AUTHORIZED`    |

- The application registers the schemes and policies (`AddAuthentication()`, `AddAuthorization()`), and for GraphQL also calls
  `AddAuthorization()` on the GraphQL server builder, from `HotChocolate.AspNetCore.Authorization`. Without it the schema can't be built.
- On gRPC the settings are `[Authorize]` and `[AllowAnonymous]` on the generated methods, unary and streaming, which ASP.NET Core's
  authorization middleware reads before the call starts. It answers with the HTTP status 401 or 403, and a gRPC client reports those as
  `Unauthenticated` and `PermissionDenied`.
- A GraphQL request is authenticated once, before any of its fields, so a field can't ask for a scheme: `AuthenticationSchemes` on a
  GraphQL host is LPAD1056. Put the schemes on the endpoint instead (`MapGraphQL().RequireAuthorization(...)`). The same goes for a policy
  that names schemes of its own (`AddAuthenticationSchemes`): HotChocolate checks its requirements against the user the endpoint
  authenticated and ignores its schemes, which no build can see.
- `AllowAnonymous` together with any of the other settings is LPAD1057, as it would turn them off. So is `[AllowAnonymous]` on the class of a
  controller or gRPC service, or one it derives from, for each operation that has such a setting.
- An operation that sets only `AuthenticationSchemes` is for the callers the application's default policy accepts, which is every caller who
  is signed in unless you changed it. That stays so beside a policy of your own on the endpoint or its group
  (`RequireAuthorization(policy => ...)`), where ASP.NET Core leaves the default policy out: both then have to pass. There the default policy
  is asked about the caller the operation's schemes know, so schemes it names itself aren't tried.
- The settings are read while the server is generated, so a name has to be a literal or a constant that no other source generator writes.
  One that can't be read is LPAD1059, and so is an empty list, a blank name (ASP.NET Core would take it for its default policy or scheme) and
  a role or scheme with a comma in it (ASP.NET Core would split it).
- The same goes for the settings that decide where an operation is served: `Group`, `RoutePrefix`, `Version` and `VersionInQueryString` of
  `[OperationHost]`, the template of a controller's `[Route]`, and `Route`, `Verb` and `Version` of an operation (or `Path` and `Verb` of
  `[ApiOperation]` on its request). One that can't be read is LPAD1059 instead of another address than the one you wrote. On gRPC it is the
  `Group` of a code-first service and the `Name` of a proto-first operation, and on GraphQL the `Name` of the field.
- Over HTTP it also goes for the `Audience` of an operation, which would otherwise be described in the `internal` document, and for the
  `Name` of `[ApiHeader]` or `[ApiQuery]` (or ASP.NET Core's `[FromHeader]` and `[FromQuery]`) on a member. Bound by the member's own name
  instead, a header that only your gateway sets could be sent by any caller.

A request can also state its own [access rules](../../concepts/authorization/), such as `[RequireScope("rockets:write")]`. In a server that
references `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`, a Minimal API endpoint, a controller action and a gRPC method ask the rules
of their request before they read it:

- A caller who is refused gets 401 or 403, or `Unauthenticated` or `PermissionDenied`, and never a 400, 422 or 428. Only the operations whose
  request has a rule are guarded, so one without a rule stays as open as it is beside them.
- The rules are added to the settings above, to a fallback policy and to `RequireAuthorization()` on the group. `[AllowAnonymousRequest]` puts
  nothing on the endpoint, so it opens none.
- `AllowAnonymous` on an operation whose request has a rule is LPAD1060, and so is `[AllowAnonymous]` on the class of its controller or gRPC
  service, or on one it derives from. The operation is left out of the server.
- A GET whose request has a rule sends `Cache-Control: private`, whatever it answers, unless the application or the handler set the header.
- Without the package the endpoint asks nothing, and the mediator refuses when the request is sent. On GraphQL it always does for now.

A generated Minimal API endpoint, with a rule or without, calls ASP.NET Core's `DisableCookieRedirect()`: with cookie sign-in it answers 401 or
403 instead of redirecting to a sign-in page, as a controller does.

Attributes you write on a host's class apply to all of its operations, if its transport reads them. One that says who may call, from where or
how often and that the transport never reads is LPAD1058:

| On the class of the host                                                                               | Controller | gRPC (code-first and proto-first) | Minimal API, GraphQL  |
| ------------------------------------------------------------------------------------------------------ | ---------- | --------------------------------- | --------------------- |
| `[Authorize]`, or your own attribute with `IAuthorizeData` or `IAuthorizationRequirementData`          | Enforced   | Enforced                          | LPAD1058              |
| `[Host]`                                                                                               | Enforced   | Enforced                          | LPAD1058              |
| `[RequiredScope]` and `[RequiredScopeOrAppPermission]` of Microsoft.Identity.Web                       | Enforced   | Enforced                          | LPAD1058              |
| An MVC filter: `[TypeFilter]`, `[ServiceFilter]`, or your own authorization, action or resource filter | Enforced   | LPAD1058                          | LPAD1058              |
| `[AllowAnonymous]`                                                                                     | Applies    | Applies                           | LPAD1058              |
| `[EnableCors]`, `[DisableCors]`                                                                        | Applies    | Applies                           | LPAD1058              |
| `[EnableRateLimiting]`, `[DisableRateLimiting]`                                                        | Applies    | Applies                           | LPAD1058              |
| `[RequireAntiforgeryToken]`                                                                            | Enforced   | LPAD1058                          | LPAD1058              |
| HotChocolate's `[Authorize]`                                                                           | LPAD1058   | LPAD1058                          | GraphQL only          |
| HotChocolate's `[Authenticated]`, `[Policy]` and `[RequiresScopes]` for composite schemas              | LPAD1058   | LPAD1058                          | In the GraphQL schema |

- A controller and a gRPC service have the attributes of the class they derive from, except one that isn't inherited, such as `[Host]` or
  `[DisableCors]`. That is LPAD1058 on the base class; put it on the host itself.
- An `[Authorize]` without a policy or roles asks for the default policy, which ASP.NET Core leaves out where the endpoint or its group has a
  policy of your own (`RequireAuthorization(policy => ...)`). Name a policy or a role on the class, or require the user in that policy too.
- HotChocolate's attributes for composite schemas only put a directive in the GraphQL schema, which a gateway enforces and the server itself
  doesn't.
- A Minimal API host is a static class that ASP.NET Core never sees, and HotChocolate reads only its own attributes. HotChocolate's
  `[Authorize]` on one mutation host applies to the whole `Mutation` type, the fields of other hosts included.
- For a Minimal API, call `RequireAuthorization(...)` or `RequireHost(...)` on the group `Map{Host}()` returns. An attribute on a
  `Configure{Operation}` hook is LPAD1058 too, as only the generated code calls the hook.
- CORS and rate limiting go on the same group, or on what `MapGraphQL()` returns: `RequireCors(...)`, `RequireRateLimiting(...)`,
  `DisableRateLimiting()`, and `WithMetadata(new DisableCorsAttribute())` to turn CORS off.
- Only MVC turns a request with a wrong antiforgery token away, and a controller needs `AddControllersWithViews()` for it. Everywhere else
  ASP.NET Core's middleware checks the token and leaves the rest to the endpoint, so `[RequireAntiforgeryToken]` does nothing, not even as
  metadata of the group. Call `IAntiforgery.IsRequestValidAsync(...)` yourself: for a Minimal API in an endpoint filter on the group, for
  GraphQL in a middleware that runs before `MapGraphQL()`. A gRPC service needs no token, as another site can only make a browser call it
  where CORS allows that. `[RequireAntiforgeryToken(false)]` asks for nothing and is not reported.
- `[RequiredScope]` is checked by the default policy, once `AddRequiredScopeAuthorization()` has added it there. Without `[Authorize]` beside it
  on the class nothing checks the scope, and no build can tell.
- MVC's filters that are about the request or the response and not the caller, such as `[RequestSizeLimit]`, `[ResponseCache]` and
  `[Consumes]`, are not reported.
- An attribute class that another source generator writes, or an attribute it puts on a host's class, is one LaunchPad's generators never see.
  An analyzer reports LPAD1058 for it, but the host is still generated, so don't turn that error off. LPAD1057 doesn't cover it: write
  `[AllowAnonymous]` on a host yourself.

LPAD1056 to LPAD1060 are errors, and what they are about is also left out of the generated server, so turning one of them off
never opens an operation or moves it: the operation is not served, or none of the host's where it is the host's own attribute or setting.

```csharp
app.MapRocketsEndpoints()
   .RequireCors("front-end")
   .RequireRateLimiting("slow")
   .AddEndpointFilter(
        async (context, next) =>
        {
            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            return await antiforgery.IsRequestValidAsync(context.HttpContext) ? await next(context) : TypedResults.BadRequest();
        }
    );
```

### API versions

`[OperationHost(Version = "1.0")]` gives every operation of the host an API version, and `[Operation<T>(Version = "2.0")]` overrides it for
one operation. A versioned operation is mapped under its version, between the prefix and the group: `{RoutePrefix}/v{version}/{group}`
([ADR-0017](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0017-versions-are-in-the-url.md)).

```csharp
[OperationHost(Version = "1.0")]
[Operation<GetRocket.Request>(Version = "2.0")]   // GET  /api/v2/rockets/{id}
[Operation<CreateRocket.Request>]                 // POST /api/v1/rockets
public static partial class RocketsEndpoints;
```

- A minor version of 0 is left out of the segment, and any other stays: `1.0` is `v1`, `2.1` is `v2.1`.
- A host with no version has no version segment. On such a host, only an operation that declares a version of its own gets one.
- The version is a part of the path and nothing else: the `api-version` query string isn't read, and the same path without the segment
  isn't mapped (404). The server needs no Asp.Versioning to route it. With `Asp.Versioning.Http` referenced, each endpoint also sends its
  version headers (see [deprecating an operation](#deprecating-an-operation)).
- A `Location` written for `[Creates]` carries the version of the operation it points at: above, `CreateRocket` answers with
  `Location: /api/v2/rockets/{id}`.
- The OpenAPI document shows the versioned paths, so a client generated from it calls them.
- A controller host is routed the same way: an action with a version gets an absolute route (`[HttpGet("/api/v2/rockets/{id:guid}")]`). A
  controller that declares its own `[Route]` gets the segment in front of it (`[Route("[controller]")]` is `v1/Rocket`). With
  `Asp.Versioning.Mvc` referenced, the controller is `[ApiVersionNeutral]`, so Asp.Versioning leaves it to routing.

#### Versions in the query string

`[OperationHost(Version = "1.0", VersionInQueryString = true)]` keeps the version out of the path and maps it with
[Asp.Versioning](https://github.com/dotnet/aspnet-api-versioning) instead, as LaunchPad 1.x did. Clients send it in the `api-version` query
string, Asp.Versioning's default reader.

```csharp
[OperationHost(Version = "1.0", VersionInQueryString = true)]
[Operation<GetRocket.Request>(Version = "2.0")]   // GET  /api/rockets/{id}?api-version=2.0
[Operation<CreateRocket.Request>]                 // POST /api/rockets?api-version=1.0
public static partial class RocketsEndpoints;

builder.Services.AddApiVersioning();
app.MapRocketsEndpoints();
```

- Minimal API hosts build one version set from the versions of their operations and map each endpoint to its own version
  (`WithApiVersionSet`, `MapToApiVersion`). Reference `Asp.Versioning.Http` and call `AddApiVersioning()`.
- Controller hosts get an `[ApiVersion]` per version on the class and `[MapToApiVersion]` on each action. Reference `Asp.Versioning.Mvc`
  and call `AddApiVersioning().AddMvc()`.

A request for a version the endpoint isn't mapped to, or with no version, answers 400 with Asp.Versioning's problem details. To accept
unversioned requests, set `AssumeDefaultVersionWhenUnspecified` and `DefaultApiVersion` in `AddApiVersioning(options => ...)`. Without
the package for the host's transport (`Asp.Versioning.Http` for Minimal API, `Asp.Versioning.Mvc` for controllers), versions aren't mapped
and LPAD1024 warns.

gRPC and GraphQL hosts have no API versions: a gRPC service is versioned by its package. `Version` and `VersionInQueryString` on them are
LPAD1021.

### MVC controllers

A `partial` class named `*Controller` (or deriving from `ControllerBase`) gets one action per operation, on the same routes as a Minimal API
host would:

```csharp
[Operation<GetRocket.Request>]
[Operation<CreateRocket.Request>]
public partial class RocketsController;   // → [ApiController, Route("api/rockets")] RocketsController : ControllerBase

// Program.cs
builder.Services.AddControllers();
app.MapControllers();
```

- The generator adds `[ApiController]`, `[Route("{RoutePrefix}/{Group}")]` and the `ControllerBase` base only when the host doesn't declare
  them. A host's own `[Route]` replaces prefix and group (`[controller]` is the host's noun), and its hand-written actions, filters and
  attributes stay as they are.
- The `[Route]` of a class the host derives from replaces them as well, as for any controller, unless the host's `[OperationHost]` sets a
  `Group` or `RoutePrefix`. An attribute of your own that derives from `[Route]` has its template in its code, where the generator can't read
  it, and is LPAD1059: write `[Route("...")]` instead.
- Actions return MVC results, so responses use MVC's formatters and `AddJsonOptions` settings, and carry `[ProducesResponseType]` for
  ApiExplorer.
- What MVC can't read is answered 400, before the request is sent: a missing or malformed body, and a route, query or header value that isn't
  of its member's type. MVC doesn't validate the body it read. The [mediator](#validation) does, so a request that breaks a rule answers 422,
  the `System.ComponentModel.DataAnnotations` attributes of a `[Validate]` type included, as on a Minimal API.
- A query or header value that isn't there follows MVC's rules, which differ from those of a Minimal API: a string that isn't nullable is a 400,
  and an empty or blank one too, and any other member gets the default of its type. Make the member nullable where the difference matters.
- Your own actions keep all of ASP.NET Core's behavior, which answers 400 for an invalid model too.
- Keryx's `ISender` is resolved inside the action, so the host's constructor is yours.
- MVC only discovers `public` controllers.

### gRPC

A `partial` class named `*Service` becomes a code-first gRPC service with [protobuf-net.Grpc](https://protobuf-net.github.io/protobuf-net.Grpc/).
The generator writes its contract too (a `[Service]` interface, one operation per request), so the contracts project needs no gRPC reference.

```csharp
[Operation<GetRocket.Request>]
[Operation<ListRockets.Request>]
public partial class RocketsService;

builder.Services.AddCodeFirstGrpc();
app.MapRocketsService();

// With protobuf-net.Grpc.Reflection referenced: the .proto to generate clients from.
File.WriteAllText("rockets.proto", RocketsService.GetProto());
```

- The service is `{package}.{Service}`: the group as the package and in PascalCase as the service, so `rockets.Rockets` and routes such as
  `/rockets.Rockets/GetRocket`, whatever the server's C# namespace.
- The whole request is the message: route, query and header binding don't apply.
- Requests and responses need `[DataContract]` with ordered `[DataMember]`s, or `[ProtoContract]` (LPAD1014). Positional records work: the
  generated code lets protobuf-net create them without a parameterless constructor.
- Nested types are named with their container (`CreateRocketRequest`), so the many `X.Request` types don't all become `message Request`.
- Messages use protobuf-net's compatibility level 300: a `Guid` or `decimal` travels as a `string`, a `DateTime` as
  `google.protobuf.Timestamp` and a `TimeSpan` as `google.protobuf.Duration`, the types a `.proto` declares, not protobuf-net's
  `bcl.proto` messages.
- protobuf-net.Grpc only carries classes. A struct request or response goes in a wrapper the generator writes, which
  protobuf-net replaces by the struct itself on the wire, so its message is the struct's. A primitive response (`bool`) travels in a
  one-field message. Void operations answer `google.protobuf.Empty`.
- A `null` response answers `NotFound`. Streams are server streaming.
- `GetProto()` is generated when the server references `protobuf-net.Grpc.Reflection`.

### Proto-first gRPC

A `partial` class that derives the service base Grpc.Tools generates from a `.proto` (`Rockets.RocketsBase`) is a proto-first gRPC service,
whatever its name. The `.proto` is yours: the generator overrides the rpc of each listed operation, matched by name, mapping the proto
request to the operation's request, sending it through Keryx and mapping the response back. Rpcs that no operation lists keep the
base class's `Unimplemented` answer, so you can write them by hand.

```proto
service Rockets {
  rpc GetRocket (GetRocketRequest) returns (RocketReply);
  rpc ListRockets (ListRocketsRequest) returns (ListRocketsReply);
  rpc DeleteRocket (DeleteRocketRequest) returns (google.protobuf.Empty);
}

// One page of rockets: ListRockets answers an OffsetPage<RocketModel> (see Paged responses). A wrapper is null when it isn't set.
message ListRocketsRequest { google.protobuf.Int32Value page = 1; google.protobuf.Int32Value page_size = 2; }
message ListRocketsReply { repeated RocketReply items = 1; int32 page = 2; int32 page_size = 3; int64 total_count = 4; }
```

```csharp
[Operation<GetRocket.Request>]
[Operation<ListRockets.Request>]
[Operation<DeleteRocket.Request>]
public partial class RocketsService : Rockets.RocketsBase;

// The mappings, written by ZeroAlloc.Mapping.
[Map<GetRocketRequest, GetRocket.Request>]
[Map<ListRocketsRequest, ListRockets.Request>]
[Map<DeleteRocketRequest, DeleteRocket.Request>]
[Map<RocketModel, RocketReply>]
[Map<OffsetPage<RocketModel>, ListRocketsReply>]
public static partial class RocketMappings
{
    // The message has no rocket type to filter by.
    [MapValue("RocketType", null)]
    public static partial ListRockets.Request Map(ListRocketsRequest src);

    // A proto message is filled in place: it has settable properties and no constructor parameters.
    public static partial void Map(RocketModel src, RocketReply existingDst);

    public static partial void Map(OffsetPage<RocketModel> src, ListRocketsReply existingDst);

    // A repeated field has no setter, so ZeroAlloc.Mapping leaves it alone: the page's items are added after the rest is mapped.
    [AfterMap]
    public static void Items(OffsetPage<RocketModel> src, ListRocketsReply dst)
    {
        foreach (var item in src.Items)
        {
            var reply = new RocketReply();
            Map(item, reply);
            dst.Items.Add(reply);
        }
    }
}

builder.Services.AddGrpc();
app.MapRocketsService();
```

- Compile the `.proto` with Grpc.Tools (`<Protobuf Include="rockets.proto" GrpcServices="Server" />`, from `Grpc.AspNetCore`) and reference
  [ZeroAlloc.Mapping](https://mapping.zeroalloc.net) (LPAD1041 without it).
- An operation is matched to the rpc of its name, or of its `[Operation<T>(Name = "…")]`; LPAD1040 when there is none. A unary or void
  operation needs a unary rpc and a stream operation a server streaming rpc (LPAD1042); client and bidirectional streaming aren't supported.
- You declare the mappings, on any `static partial` class in the server: `[Map<ProtoRequest, Request>]` for each request (or its `Input`
  type) and `[Map<Response, ProtoResponse>]` for each response; `[ReverseMap]` covers both directions. A mapping the generator needs and
  can't find is LPAD1043, which names the attribute to add. The generator can't declare them for you: ZeroAlloc.Mapping's generator only
  sees the code you write, not other generators' output.
- ZeroAlloc.Mapping's usual form builds the destination through its constructor, which leaves a proto message empty. For a proto message,
  declare the update-in-place form, `public static partial void Map(Response src, ProtoResponse existingDst);`, and the generator fills a new
  message through it (LPAD1044 without it).
- Nested messages, repeated fields and well-known types (`Timestamp`, a `Guid` carried as a `string`) are yours to map, with ZeroAlloc.Mapping's
  own tools: a nested `[Map]`, `[MapProperty]`, `[MapValue]` or an `[AfterMap]` hook that sets what the property matching can't.
- Void operations answer an empty response message (`google.protobuf.Empty`), and a `null` response `NotFound`.
- A union response answers its value case; an error case throws its status with its name in the `case` trailer, as on code-first hosts. The
  `Errors` of an `Invalid` or `UnprocessableEntity` are in the `validation-failures-bin` trailer, as there. The `case-bin` trailer carries the case only when you map it to a proto message (`[Map<NotReady, NotReadyError>]`, filled in place), so a
  client can decode it with its own copy of the `.proto`.
- `[OperationHost(Group)]` doesn't apply: the `.proto` names the service (LPAD1021).

### GraphQL mutations

A `partial` class named `*Mutations` (or with `[ExtendObjectType(OperationTypeNames.Mutation)]`) gets one HotChocolate mutation per
operation, taking the request as its single `request` argument:

```csharp
[ExtendObjectType(OperationTypeNames.Mutation)]
[Operation<CreateRocket.Request>]
[Operation<EditRocket.PatchRequest>(Input = typeof(EditRocketPatchRequest))]
[Operation<DeleteRocket.Request>]
public partial class RocketMutation;

builder.Services.AddGraphQLServer().AddQueryType().AddMutationType().AddRocketMutation();
// mutation { createRocket(request: { name: "Falcon" }) { id } }
```

- Field names are the operation names in camelCase, or `[ApiOperation(GraphQLName)]`. A field declared on two mutation hosts is LPAD1009.
- `Add{Host}()` names nested inputs and responses after their container (`CreateRocketRequest`, `CreateRocketResponse`), so the many nested
  `Request` types don't collide; other inputs keep HotChocolate's `…Input` names. LaunchPad.HotChocolate's `NestedTypeNameTypeInterceptor`
  leaves those names as they are.
- A void operation answers `Boolean!` (`true`). A stream isn't a mutation (LPAD1015, skipped).
- An operation is a mutation unless its verb is GET; one inferred as a query on a mutation host is LPAD1019. Set
  `[ApiOperation(GraphQLOperation = GraphQLOperation.Mutation)]` to keep it.
- `Input` types work as on HTTP. An input implementing LaunchPad's `IOptionalTracking<TRequest>` gets its `Create()` from another generator,
  which counts.
- The summary (or XML documentation) is the field's description; `Policy`, `Roles` and `AllowAnonymous` become HotChocolate authorization,
  and `AuthenticationSchemes` is LPAD1056 (see [authorization](#authorization)).
- A request with [access rules](../../concepts/authorization/#graphql) puts HotChocolate's `@requiresScopes` or `@authenticated` on its field.

**Queries aren't generated.** They usually return `IQueryable` with paging, filtering and projections, which a mediator response can't; a
`*Queries` host is LPAD1017. Write queries by hand.

## Binding and responses

- Route tokens bind to the request member of the same name; a token without a member is LPAD1003, an `[ApiRoute]` member missing from the
  route is LPAD1004.
- GET and DELETE take the other members from the query string; complex members there are LPAD1005. POST, PUT and PATCH take the whole
  request as the JSON body, and route values are applied on top (`request with { Id = id }` for records).
- Route, query and header values must be parsable: primitives, enums, `Guid`, date and time types, or anything with `IParsable<T>` or a
  static `TryParse` (LPAD1007). [Domain primitives](../../concepts/domain-primitives/) of one value, strong IDs among them, and smart
  enums implement `IParsable<T>`, so they bind. A type may implement the interface explicitly, as `bool` and `char` do.
- `[ApiQuery]`, `[ApiHeader]`, `[IfMatch]` (see [optimistic concurrency](#optimistic-concurrency)), `[ApiBody]`, `[ApiService]` and `[ApiIgnore]` on a member override the defaults; ASP.NET Core's `[FromRoute]`
  and friends are honoured too. The `Name` of the attribute that binds a member is its name on the wire, whatever name another attribute, such
  as `[Display]`, gives it.
- gRPC and GraphQL carry the request as one value, so `[ApiRoute]`, `[ApiQuery]`, `[ApiHeader]`, `[ApiBody]` and ASP.NET Core's `[FromRoute]`
  and friends have no effect there, and one request can be served over HTTP and over them. A member with `[IfMatch]` or `[IdempotencyKey]`
  is sent like any other, and means the same to the handler.

| Response              | Server answers                                                                       |
| --------------------- | ------------------------------------------------------------------------------------ |
| `T`                   | 200 (201 for creates, 202 for `[Starts<T>]`) with JSON                               |
| `T?`                  | the value, or 404 for `null`                                                         |
| none / `NoContent`    | 204                                                                                  |
| `IAsyncEnumerable<T>` | newline-delimited JSON (`application/x-ndjson`), one item per line, flushed per item |
| a union               | its value case as above, each error case as a problem (see below)                    |

A binding failure answers 400, with a ProblemDetails body when the application calls `AddProblemDetails()`. Generated endpoints describe
their parameters, bodies and responses to ApiExplorer, so OpenAPI documents them like hand-written ones.

### Union responses

A handler can return a union response, its value case and its error cases, instead of throwing (ADR-0006). A union is a C# 15 union: a
`union` declaration, or the same shape written by hand (see the [union types design](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/design/union-types.md)). The generators know it by `System.Runtime.CompilerServices.UnionAttribute` or `IUnion`. Its case types
are the parameter types of its public one-parameter constructors. An error case is known by its name or by `[ApiError]`; the value case is
the first case that is neither, and a union has exactly one.

LaunchPad's standard problem cases in `Rocket.Surgery.LaunchPad.Foundation` (`NotFound`, `Invalid`, `UnprocessableEntity`, `Unauthorized`, `Forbidden`,
`Conflict`, `PreconditionFailed`) match the name rules below. A union may list `Problem` itself as a case: it answers each standard case by its runtime type, and
any other problem as 500. A problem's detail, title, link, instance and properties fill the transport's error shape (below).

```csharp
public sealed record RocketNotFound(Guid Id);
[ApiError(422, GrpcStatus = 9, GraphQLCode = "UNPROCESSABLE")] public sealed record NotReady(string Reason);

public union LaunchRocketResult(RocketModel, RocketNotFound, NotReady);
public static class LaunchRocket { public sealed record Request(Guid Id) : IRequest<LaunchRocketResult>; }
```

The value case answers like a plain response: 200, 201 with `[Creates]`, 204 for Foundation's `NoContent`, 404 when it or the union
(`LaunchRocketResult?`) is nullable and null. An error case's status comes from `[ApiError]` on its type, or else from its name, ignoring an `Error`, `Exception`, `Problem`,
`Failure` or `Result` ending:

| Name starts or ends with            | HTTP | gRPC                 | GraphQL code          |
| ----------------------------------- | ---- | -------------------- | --------------------- |
| `NotFound`                          | 404  | `NotFound`           | `NOT_FOUND`           |
| `Unauthorized`, `Unauthenticated`   | 401  | `Unauthenticated`    | `UNAUTHENTICATED`     |
| `Forbidden`                         | 403  | `PermissionDenied`   | `FORBIDDEN`           |
| `Conflict`                          | 409  | `FailedPrecondition` | `CONFLICT`            |
| `PreconditionFailed`                | 412  | `Aborted`            | `PRECONDITION_FAILED` |
| `Validation`, `UnprocessableEntity` | 422  | `InvalidArgument`    | `BAD_USER_INPUT`      |
| `Invalid`                           | 400  | `InvalidArgument`    | `BAD_USER_INPUT`      |

`[ApiError(statusCode)]` sets the HTTP status; its gRPC status and GraphQL code default to the ones for that status. A second case that
matches no name and has no `[ApiError]` is LPAD1028. Each transport carries the case name, so cases that share a status stay distinct:

- **HTTP**: ProblemDetails (`application/problem+json`) with the status, the case name in a `case` extension and the case's members as
  camel-cased extensions; a problem's detail, title, link (as `type`) and instance fill those fields and its properties are extensions.
  In OpenAPI each status has a schema per case, keyed on `case` (see [OpenAPI documents](#openapi-documents)).
- **gRPC**: an `RpcException` with the status, the case name in the `case` trailer and the case, serialized by protobuf-net, in the
  `case-bin` trailer (left out for a case without members). A problem's detail is the status message and it has no `case-bin`; the `Errors` of
  an `Invalid` or `UnprocessableEntity`, or of a case of your own whose member is a dictionary of `ValidationError[]` by path, are in the
  `validation-failures-bin` trailer, and follow the detail in the status message, one on each line (see [Validation](#validation)). A case with members needs `[DataContract]` or `[ProtoContract]` (LPAD1014), and
  `GetProto()` declares its message.
- **GraphQL**: an error whose `extensions.code` is the code from the table (or `[ApiError(GraphQLCode)]`), with the case name in
  `extensions.case` and the case's members as extensions. A problem's detail is the error message and its properties are extensions. The
  codes follow the convention most GraphQL servers and clients use.

A stream of unions (`IAsyncEnumerable<LaunchRocketResult>`) streams its value cases and ends with the first error case: over HTTP, as the
response's ProblemDetails when nothing was written yet, otherwise as a last NDJSON line holding the problem; over gRPC, as the `RpcException`
above. GraphQL hosts skip streams (LPAD1015).

A stream has no response to answer with, so it can also fail by throwing, when its first item is asked for. A request with no response (an
`IRequest`) has none either, and throws the same exceptions. They are in `Rocket.Surgery.LaunchPad.Foundation`, except
`ValidationFailedException`, which is in `Rocket.Surgery.LaunchPad.Validation` and is thrown for a request that does not meet its rules, one
whose response has no case for the failures included:

| Exception                   | HTTP | gRPC                 | GraphQL code      | `case`                                       |
| --------------------------- | ---- | -------------------- | ----------------- | -------------------------------------------- |
| `NotFoundException`         | 404  | `NotFound`           | `NOTFOUND`        |                                              |
| `NotAuthenticatedException` | 401  | `Unauthenticated`    | `UNAUTHENTICATED` | `Unauthorized`                               |
| `NotAuthorizedException`    | 403  | `PermissionDenied`   | `FORBIDDEN`       | `Forbidden`                                  |
| `RequestFailedException`    | 400  | `FailedPrecondition` | `FAILED`          |                                              |
| `ValidationFailedException` | 422  | `InvalidArgument`    | `BAD_USER_INPUT`  | `UnprocessableEntity`, over gRPC and GraphQL |

`NotAuthenticatedException` is for a caller who isn't signed in and `NotAuthorizedException` for one who is and may not do this. Both are
answered as the `Unauthorized` and `Forbidden` cases of a union response, so a client handles a refusal the same way wherever it comes from.
Over HTTP the exception handler answers an exception as ProblemDetails, so the application calls `UseExceptionHandler()`; over gRPC
LaunchPad's interceptors answer it.

Over gRPC the exception's message, `Title`, `Link`, `Instance` and `Properties` travel in the binary trailer `problem-details-bin`, as UTF-8 JSON:
`{"type": ..., "title": ..., "detail": ..., "instance": ..., "properties": {...}}`, with only the members that are set. A property can have any name and
any text. Its value is written with the metadata the HTTP JSON options have for its type, and as its `ToString()` where they have none.
Never put a secret in one: over every transport they go to the client.

A GraphQL error has the message of one of these exceptions, and of an exception of your own that implements `IProblemDetailsData`, whose code
is `UNKNOWN`. For any other exception a field throws it says what HotChocolate says, `Unexpected Execution Error`, without a code. The
exception's message and stack trace are in its extensions only where HotChocolate's `IncludeExceptionDetails` is on. By default that is while
a debugger is attached; to have it in development:

```csharp
builder.Services.AddGraphQLServer().ModifyRequestOptions(options => options.IncludeExceptionDetails = builder.Environment.IsDevelopment());
```

A `null` response still answers 404 for a nullable response that isn't a union. An operation that answers once does not report a failure
by throwing: its failures are cases of its response, and any other exception answers as an unexpected error (500 over HTTP). The one
exception is a request that breaks its rules and whose response has no case for that, which [validation](#validation) reports when you build.

### Optimistic concurrency

To keep one caller from overwriting another's change, a response carries an entity tag of what it describes, and a request that changes
it sends back the entity tag it read. Over HTTP those travel in the `ETag` and `If-Match` headers, and an entity tag that is no longer current answers 412. Mark a member of the response `[ETag]`, of the type the handler makes its entity tag from, and a member of the request `[IfMatch]`, a list of that type, and give the response a
`PreconditionFailed` case:

```csharp
public sealed record RocketModel(Guid Id, string Name)
{
    [ETag] public int Version { get; init; }
}

public static partial class EditRocket
{
    public sealed record Request(Guid Id, string Name) : IRequest<Result>
    {
        [IfMatch] public IReadOnlyList<int>? IfMatch { get; init; }
    }

    public union Result(RocketModel, NotFound, PreconditionFailed);

    public sealed partial class Handler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            if (await dbContext.Rockets.FindAsync([request.Id], cancellationToken) is not { } rocket) return new NotFound();
            if (request.IfMatch is { } tags && !tags.ContainsEntityTag(rocket.Version)) return new PreconditionFailed("The rocket changed since it was read.");
            // ... change the rocket, add one to its version and save it
        }
    }
}
```

An entity tag member is a `string`, a `byte[]` or any type that implements both `ISpanParsable<T>` and `ISpanFormattable`: an `int` or
`long` counter, a `Guid`, a `DateTimeOffset`, or a domain primitive such as a strong ID of a referenced library. Any other type is
LPAD1046. An `[IfMatch]` member may also be a list of one of these types. The handler decides what the entity tag is made from (a counter, a row version, a timestamp); the caller treats it as opaque
whatever its type.

- **`[ETag]`** on a response member: the Minimal API and controller servers send it as the `ETag` header of a successful answer, in
  quotes. A string is sent as it is (a value that already is an entity tag, `"abc"` or `W/"abc"`, keeps its quotes), a `byte[]` in base
  64, and any other type formatted with the invariant culture (a date or time in its round-trip format, `O`, which has no spaces, and a
  `DateTime` is read back with the kind it was written with, UTC for one, whatever the time zone of the server is). A null
  or empty one sends no header. The member stays part of the response, so gRPC and GraphQL callers, and a list of items, have it too.
- **`[IfMatch]`** on a request member: the HTTP servers read it from the `If-Match` header, without the quotes and the weak prefix, and
  parse it as the member's type with the invariant culture (a `byte[]` from base 64). `*` matches any current value, so it reads as no
  entity tag, and so does an empty header. An entity tag that doesn't parse answers 400 as problem details, and the handler doesn't run. A nullable member makes the header optional: without it, or with `*`, the handler gets null and skips its
  check. A member that isn't nullable makes the header required: a request without it, or with `*`, answers 428 Precondition Required as
  problem details, which tells the caller to read the resource and send its entity tag, and the handler doesn't run. That holds for a
  request with a body too. A reference type in code without nullable annotations (`#nullable disable`) may be null, so its
  header is optional. gRPC and GraphQL carry the member as an ordinary member of its type.
  Protocol Buffers can't tell an empty list from none, so a gRPC caller that sends an empty one is a caller without an entity tag. For a
  change that must not go ahead without one, leave the null check out: `!request.IfMatch.ContainsEntityTag(rocket.Version)` refuses it.
- **A list of entity tags**: a caller may send every version it holds (`If-Match: "7", "8"`), and the change goes ahead when one of them is
  current. An `[IfMatch]` member that is an array, a `List<T>` or an interface a list implements (`IReadOnlyList<T>`, `IEnumerable<T>`)
  gets all of them, several `If-Match` headers included, and `ContainsEntityTag` (in `Rocket.Surgery.LaunchPad.Foundation`) says whether
  the current one is among them. A `byte[]` is one entity tag, and `IReadOnlyList<byte[]>` a list of them; a list of
  `byte` or of nullable items is LPAD1046. When one entity tag of the list doesn't parse or has no closing quote, or `*` is among others, the whole header answers 400: the handler never sees a part of what the caller sent. A
  member that is a single value answers 400 for a header that lists several, for the same reason.
- **Weak entity tags** match as strong ones do. A proxy that compresses an answer often turns its `ETag` into a weak one, `W/"7"`, and
  the caller can only send back what it got. RFC 9110 asks for a strong comparison of `If-Match`, in which a weak entity tag never
  matches, so every write through such a proxy would answer 412.
- **`PreconditionFailed`** (in `Rocket.Surgery.LaunchPad.Foundation`, or any case named so) answers 412, gRPC `Aborted`, GraphQL
  `PRECONDITION_FAILED`. It is for a stale entity tag; `Conflict` (409) is for a request that clashes with data the caller couldn't have
  known about, such as a name that is already taken.

The servers compare nothing on a write: only the handler holds the current entity tag in the same transaction as the change. The OpenAPI
document lists the `If-Match` header, the `ETag` header of the answer and the 412, and describes both headers as strings whatever the
members' type; the description of `If-Match` says when it may list several entity tags. For a member that isn't nullable it marks `If-Match` required and lists the 428. A patch operation carries its entity tag to the request it patches ([Entity tags on a patch](#entity-tags-on-a-patch)).

#### Conditional GET

A client that already holds a response can ask for it again cheaply. A GET whose response has an `[ETag]` member sends
`Cache-Control: private, no-cache` with its answer, so the client keeps the response and asks again with `If-None-Match` before it uses it.
When the request's `If-None-Match` matches the entity tag of the answer, the Minimal API and controller servers answer 304 Not Modified
with the `ETag` and `Cache-Control` headers and no body.

The handler still runs. The server compares after it, with the entity tag of the response it returned, and drops the body: a conditional
GET saves the transfer, and costs the server as much as any other GET. There is no `[IfNoneMatch]` member and no `NotModified` case
([ADR-0015](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0015-entity-tags-are-explicit-members.md)), so a handler can't skip its work for a current entity tag, and gRPC and GraphQL,
which have no 304, are unchanged.

- The comparison is weak: a `W/` prefix on either side is ignored. `If-None-Match` may list several entity tags, and matches when any of
  them does; `*` matches any response.
- Only the value case of the response answers 304. An error case, or a null response that answers 404, answers as it always does, without
  `Cache-Control` (or with `private`, where the request has an [access rule](#authorization)).
- A `Cache-Control` the application sets before the endpoint answers (a middleware, `[ResponseCache]` on a controller, or a handler
  through `IHttpContextAccessor`) is kept, on the 200 and on the 304.
- Other verbs, and responses without an `[ETag]` member, are unchanged.

The OpenAPI document lists the `If-None-Match` header and the 304 of such a GET, and the `Cache-Control` header of both answers.

### Long-running work

An operation that starts work it doesn't finish before it answers responds 202 Accepted, and tells the caller where to follow the work.
Mark its response `[Starts<TRequest>]` (or `[Starts(typeof(TRequest))]` where generic attributes aren't available), where `TRequest` is
the request of the operation that reports the work's progress, and give it a `[RetryAfter]` member for how long the caller waits before it
asks:

```csharp
public sealed record LaunchStatus(Guid Id, LaunchState State);

public static partial class GetLaunchStatus
{
    public sealed record Request(Guid Id) : IRequest<LaunchStatus?>;

    public sealed partial class Handler(LaunchQueue queue)
    {
        private ValueTask<LaunchStatus?> Handle(Request request, CancellationToken cancellationToken) => new(queue.Find(request.Id));
    }
}

public static partial class StartLaunch
{
    public sealed record Request(Guid RocketId) : IRequest<Response>;

    [Starts<GetLaunchStatus.Request>]
    public sealed record Response(Guid Id)
    {
        [RetryAfter] public TimeSpan? RetryAfter { get; init; }
    }

    public sealed partial class Handler(LaunchQueue queue)
    {
        private async ValueTask<Response> Handle(Request request, CancellationToken cancellationToken)
        {
            var id = await queue.EnqueueAsync(request.RocketId, cancellationToken);
            return new Response(id) { RetryAfter = TimeSpan.FromSeconds(5) };
        }
    }
}

[Operation<GetLaunchStatus.Request>(Route = "{id}/status")]
[Operation<StartLaunch.Request>]
public static partial class LaunchesEndpoints;
```

`POST /api/launches` answers 202 with the response as its body, `Location: /api/launches/{id}/status` filled from the response's `Id`, and
`Retry-After: 5`. The caller then polls `GET /api/launches/{id}/status` until the work is done.

- The `Location` is resolved from the response's members as it is for `[Creates]`: the status operation is looked for as a GET on the
  same host first, then on any other host of the same transport. When none is found, or a route value has no matching member, the
  operation answers 202 without a `Location`, and LPAD1023 says why.
- `[RetryAfter]` goes on a member that is a whole number of seconds (`int`, `long`) or a `TimeSpan`, either of them nullable (LPAD1048
  otherwise). The Minimal API and controller servers send it as the `Retry-After` header of a successful answer, in seconds, a
  `TimeSpan` rounded up. A null one sends no header. It works on any response, not only one marked `[Starts<T>]`.
- A response either identifies a resource that exists now or work that finishes later, so `[Starts<T>]` and `[Creates]` on the same
  response is LPAD1047.
- gRPC and GraphQL return the response as it is, with its members, so their callers read the id and the delay from it.
- The OpenAPI document lists the 202 with its `Location` and `Retry-After` headers.

LaunchPad runs nothing in the background: the handler starts the work however the application likes, on a queue, a hosted service or
another process, and the status operation's handler reads how far it got.

### Idempotency

A caller that loses the answer to a request doesn't know whether it ran, and sending it again must not do the work twice. The caller
sends a key it chose with each try, and the request marks the string member that carries it `[IdempotencyKey]`
([ADR-0016](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0016-idempotency-is-a-mediator-behavior.md)):

```csharp
public static partial class LaunchRocket
{
    public sealed record Request(Guid Id) : IRequest<Result>
    {
        [IdempotencyKey] public string? IdempotencyKey { get; init; }
    }

    public union Result(LaunchRecordModel, NotFound, UnprocessableEntity, Conflict);
}
```

The Minimal API and controller servers read the member from the `Idempotency-Key` header, and the OpenAPI document lists it. gRPC and
GraphQL carry the member as any other.

The key is honored in the mediator, so every transport behaves alike. Foundation writes an idempotency behavior into every Keryx host. It
looks the key up in the `IIdempotencyStore`: a key it has seen is answered with the response stored for it, and the handler does not run.
The first request with a key runs, and what its handler returned is stored, a value case or an error case alike, unless it refuses the caller.

- A request without a key (a null member, or an empty text as a gRPC client sends for a member that isn't set) runs as usual and stores
  nothing.
- A key has 255 characters at most, no control character, and is valid Unicode. One that breaks this rule is answered with the `UnprocessableEntity` case (or `Problem`, 422),
  and the handler does not run.
- Two requests that arrive at once with one key run the handler once. The other is answered with the `Conflict` case, or with the stored
  response where the first is done by then.
- Validation runs first, so a request that fails it stores nothing and can be corrected and sent again with the same key. A handler that
  throws stores nothing either, and releases the key, so a retry runs.
- An `Unauthorized` or `Forbidden` case, any other case that answers 401 or 403, and a `Problem` that is one of them are not stored. A
  caller who signs in or is given the right can send the request again with the same key.
- A key belongs to its operation and its caller: the same key sent to two operations runs both, and so does the same key sent by two
  callers. See the next section.
- A response is kept 24 hours (`IdempotencyOptions.Expiration`), and a key without one is in use for 5 minutes at most
  (`IdempotencyOptions.InUseExpiration`). Change either with
  `services.Configure<IdempotencyOptions>(o => o.InUseExpiration = TimeSpan.FromMinutes(15))`. A time that isn't positive, or is longer than
  3650 days, stops the application when it starts.
- The response is stored as JSON through the application's JSON options, with no reflection. Its value case must be in a JSON context,
  as it is for the HTTP servers, and LaunchPad's standard problems are in Foundation's. A problem of a kind LaunchPad doesn't know is not
  stored.

A Keryx host that references `Microsoft.Extensions.Caching.Hybrid` gets the default store, which keeps the entries in HybridCache. It
narrows the window for a double run and does not close it: an entry can be evicted, or lost when the process restarts, and a retry after
that runs the handler again. An application that has no distributed cache keeps its entries in memory, where only the process that ran a
request knows its key. An application that needs the window closed registers its own `IIdempotencyStore`, for example one that
writes the key in the same transaction as its data, and it replaces the default. Without HybridCache and without a store of its own, a
host runs every request, and a warning in the log says so when it starts.

The default store needs version 10 or later of `Microsoft.Extensions.Caching.Hybrid`. Two things can keep it from doing its work, and neither
fails the request:

- **The distributed cache can't be reached.** The request runs, and a warning says that its key wasn't checked. Its response is known only in
  the memory of the process that ran it, also once the cache is back. Where the cache goes away while a handler runs, other processes answer a
  retry with the `Conflict` case until the key is no longer in use. A process that starts during such a time takes nothing the cache had
  before, and warns when it runs a request the cache has an entry for.
- **The response is larger than HybridCache takes** (`HybridCacheOptions.MaximumPayloadBytes`, 1 MB, the key included). The caller gets it, and a warning
  names the operation. A retry is answered with the `Conflict` case while the key is in use, and runs the handler again after that.

A store that fails when a response is stored or a key is released doesn't change what the caller gets either: the response, or the
handler's own exception. The log names the operation, and a retry gets the same as for a response that is too large. A store of your own
that fails when a key is looked up or marked in use does fail the request, before its handler runs.

Two misuses of a key are answered through the response's cases, as the IETF draft for the header says, and the handler does not run:

- A key sent again with a different request is answered with the `UnprocessableEntity` case (422). Requests are compared by a hash of
  their JSON, written through the application's JSON options without the key member, so a request with an `[IdempotencyKey]` member must
  be in a JSON context even where only gRPC carries it.
- A key whose first request is still running is answered with the `Conflict` case (409). Once the first is answered, the same key
  replays its response.

The response needs both cases, or a `Problem` case, which carries either: a request with an `[IdempotencyKey]` member whose response
has neither is LPAD1051. A key is marked in use when its first request begins, for `IdempotencyOptions.InUseExpiration`. Where the
process is killed before the request is answered, a retry gets `Conflict` until that time is over and then runs. The time is not renewed, so
make it longer than your slowest handler takes: a retry that comes after it runs the handler a second time beside the first. The caller of
the first still gets its answer, and a warning says how long it took. Each of the two gets the answer of its own run, and later retries get the
one that was stored first: a run that fails, or is refused, never takes back the answer of the other. A different request that comes with the
key after that time runs as well, and the key is its own from then on: the response of the first is not stored, which a warning says, and a retry of the
first is answered with the `UnprocessableEntity` case.

The default store marks a key in use once in each process, and reads the distributed cache before its own memory, so what another process
stored counts. Only two processes that change a key at the same moment can miss each other. A store of an application's own does it across processes when its methods are
atomic: `TryAddAsync` adds an entry only where there is none, and `TryReplaceAsync` and `TryRemoveAsync` change one only while it is the one
they are given, as an update of a row with the old value in its condition does. An entry whose expiration is over must not count for any of
them, even when its row is still there: check the time in each query, and have `TryAddAsync` take over such a row. Otherwise a key that a killed process
left in use stays so until something deletes the row. An entry
that can't be read any more, because an older version of the application wrote it, is replaced by the first request that comes
(`TryReplaceAsync`), which then runs. The keys a store is given have 450 characters at most, however long the name of the operation or the
ID of the caller is: a longer one is hashed.

The log says at the level Information when an operation was answered with a stored response, and when it wasn't run because its key is in
use. Neither these entries nor the warnings name the key or the caller. A warning has the exception of the store with it, whose own text may.

A key that is not a string is LPAD1049.

#### Whose key it is

A key is scoped to the caller that sent it, so two callers who happen to choose the same key don't see each other's responses. The
caller is named by the `IIdempotencyScope` registered in the container:

- In an ASP.NET Core application, `Rocket.Surgery.LaunchPad.AspNetCore` registers `UserIdempotencyScope`, which names the authenticated
  user by the `NameIdentifier` claim, or else the `sub` claim, and the claim's issuer, or the authentication type where the claim has none. Two users who send the same key each run the handler,
  and a user who sends a key twice gets the stored response.
- A caller who is signed in with neither claim can't use a key, since two of them would get each other's responses. The request fails with an
  exception that names the operation, before anything is looked up. Only authenticated identities count, and a caller who has several needs
  an ID in each.
- Where the HTTP request doesn't say who it is, the scope can't tell either, and a request with a key fails: in a background service, in a
  method of a SignalR hub over long polling, and on the connection of a hub or a WebSocket whose request nobody signed in for, as in a Blazor Server page. See below for a
  scope of your own.
- An anonymous HTTP request and a host without the ASP.NET Core package have no caller: the key belongs to the operation alone, and every
  caller without one shares it.

With `Rocket.Surgery.LaunchPad.Authorization` a key belongs to the caller that package checked: the token's issuer, the user's ID and the
client, or a service identity. A signed-in caller without an ID is an error there too, and
so is a service scope for which nothing says who the caller is ([Authorization](../../concepts/authorization/#stored-answers)).

To scope keys otherwise, register your own `IIdempotencyScope`. It replaces the default whether it is registered before or after
LaunchPad's joints. This one is for an API that client applications call for themselves too, with tokens that have a `client_id` and no user:

```csharp
public sealed class ClientIdempotencyScope(IHttpContextAccessor accessor) : IIdempotencyScope
{
    private readonly UserIdempotencyScope _users = new(accessor);

    public IdempotencyCaller GetCaller()
    {
        var user = _users.GetCaller();
        if (!user.IsUnknown) return user;

        // One token and nothing else, which says nothing of a user: that of a client that calls for itself.
        return accessor.HttpContext?.User.Identities.Where(identity => identity.IsAuthenticated).ToArray() is [var token]
         && !token.HasClaim(claim => claim.Type is ClaimTypes.NameIdentifier or "sub")
         && token.FindFirst("client_id") is { } client
         && !string.IsNullOrWhiteSpace(client.Value)
                ? IdempotencyCaller.Named(string.Join(':', new[] { "client", client.Issuer, client.Value, token.AuthenticationType ?? "" }.Select(Uri.EscapeDataString)))
                : IdempotencyCaller.Unknown;
    }
}

services.AddSingleton<IIdempotencyScope, ClientIdempotencyScope>();
```

Use it only where your issuer puts an ID in the token of every user. A user's token without one looks like the token of its client, and all
users of that client would get each other's responses.

Code that knows its caller better than the HTTP request can say so for the calls it makes, such as a hub filter or a worker:

```csharp
public sealed class CallIdempotencyScope(IHttpContextAccessor accessor) : IIdempotencyScope
{
    private static readonly AsyncLocal<Call?> Current = new();
    private readonly UserIdempotencyScope _users = new(accessor);

    // Says who the caller is until it is disposed. Call it in the async method that makes the call.
    public static IDisposable Begin(IdempotencyCaller caller) => Current.Value = new(caller);

    public IdempotencyCaller GetCaller() => Current.Value is { } call ? call.Caller : _users.GetCaller();

    private sealed class Call(IdempotencyCaller caller) : IDisposable
    {
        public IdempotencyCaller Caller { get; private set; } = caller;

        // What the call started and left running isn't the caller's any more.
        public void Dispose() => Caller = IdempotencyCaller.Unknown;
    }
}

public sealed class IdempotencyHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext context, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        // The user of the connection, by the same name as in an HTTP request.
        var caller = context.Context.User is { } user ? UserIdempotencyScope.CallerOf(user) : IdempotencyCaller.Unknown;
        using (CallIdempotencyScope.Begin(caller)) return await next(context);
    }
}

services.AddSingleton<IIdempotencyScope, CallIdempotencyScope>();
services.AddSignalR(options => options.AddFilter<IdempotencyHubFilter>());
```

A worker sends within `using (CallIdempotencyScope.Begin(IdempotencyCaller.Named("worker:clean-up")))`. So does whatever handles items of a
queue, for each item: a loop that a user's call started would otherwise go on as that user until the call ends. An application in which nobody ever signs
in can register a scope that always answers `IdempotencyCaller.Anonymous`. Don't answer that, or one fixed name, only because there is no
`HttpContext`: somebody may be signed in there.

A scope answers one of three things:

- `IdempotencyCaller.Named(name)`: the key is this caller's alone. A name that is null, blank or not valid Unicode is the same as `Unknown`.
- `IdempotencyCaller.Unknown`: there is a caller that can't be told from others, and the request fails.
- `IdempotencyCaller.Anonymous`: there is no caller, and the key is shared by everyone without one.

The store sees the scope in the key it is given: `{operation}:{key}` without a caller, `{operation}@{caller}:{key}` with one, the caller
escaped so that no caller and key can make the key of another.

### Paged responses

An operation that lists things can answer one page at a time. Foundation has two page shapes, plain types an operation uses as its
response, and two interfaces that name the request members which pick the page:

| Shape       | Request members (interface)               | Response                                                          |
| ----------- | ----------------------------------------- | ----------------------------------------------------------------- |
| Cursor page | `After`, `Limit` (`ICursorPageRequest`)   | `CursorPage<T>`: `Items`, and `Next`, the cursor of the next page |
| Offset page | `Page`, `PageSize` (`IOffsetPageRequest`) | `OffsetPage<T>`: `Items`, `Page`, `PageSize` and `TotalCount`     |

```csharp
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

public static partial class ListRockets
{
    [Validate]
    public sealed record Request(
        RocketType? RocketType,
        [property: InclusiveBetween(1, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, 100)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    public readonly union Result(OffsetPage<RocketModel>, UnprocessableEntity);

    public sealed partial class Handler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var page = request.Within(defaultPageSize: 10, maxPageSize: 100);
            var query = dbContext.Rockets.Where(r => request.RocketType == null || r.Type == request.RocketType);
            var total = await query.LongCountAsync(cancellationToken);
            var items = await query.OrderBy(r => r.SerialNumber).Skip(page.Skip).Take(page.PageSize).Select(r => r.ToModel()).ToListAsync(cancellationToken);
            return new OffsetPage<RocketModel>(items, page.Page, page.PageSize, total);
        }
    }
}
```

`Within` turns what the request asks for into a page to read, within limits your application chooses: the first page and your default size
where the request doesn't say, never a page before the first, and a size from 1 to your maximum (a caller that asks for 0 gets 1). `Skip`
is the number of items before the page. It stops at `int.MaxValue`, where `(page - 1) * size` would overflow and start over. A default
or maximum below 1, or a default above the maximum, throws when a request is handled. A request for a cursor page has
`request.LimitWithin(defaultLimit, maxLimit)`, which gives the number of items to read. Neither refuses a value. The validation rules above
do that before the handler runs, so a caller that asks for 500 items gets a validation failure; without them it would get 100.

The Minimal API and controller servers send an [RFC 8288](https://www.rfc-editor.org/rfc/rfc8288) `Link` header with each page. For
`GET /v1/rockets?page=2&pageSize=3` of 7 rockets:

```http
Link: </v1/rockets?page=1&pageSize=3>; rel="first", </v1/rockets?page=1&pageSize=3>; rel="prev", </v1/rockets?page=3&pageSize=3>; rel="next", </v1/rockets?page=3&pageSize=3>; rel="last"
```

- A cursor page links `rel="next"` with the request's `after` set to `Next`, and sends no `Link` on the last page, whose `Next` is null.
  The cursor is whatever the handler can resume from, such as the key of the last item; the caller treats it as opaque.
- An offset page links `first` and `last`, and `prev` and `next` where there is one. The last page is the one `OffsetPages.Count` gives.
- A link is the request's own path and query string with the page member set, so it keeps the request's other query parameters and its
  API version. The member is the one that implements `ICursorPageRequest.After` or `IOffsetPageRequest.Page`, or failing that the member
  named `After` or `Page`, by its query string name.
- gRPC and GraphQL carry the page as it is: their callers read `Next`, or `Page` and `TotalCount`, from it. The page types are protobuf-net
  contracts, and every item type needs one too.
- The JSON context manifest lists the page type and its item type, so the application's JSON context declares both.
- The OpenAPI document describes the page schema (`CursorPageOfRocketModel`, `OffsetPageOfRocketModel`) and the `Link` header of the
  answer.
- A page can be the value case of a union response: the `Link` header is sent for the value case only.

Page or stream? A stream (`IStreamRequest<T>`) writes every item as it is read, which suits a caller that wants all of them, such as an
export, a worker or a server talking to another, and holds no state between items. A page suits a caller that shows a few items at a
time and asks for more, such as a user interface or a public API, and lets the server bound the work of one request. Prefer a cursor page
when the list changes while it is read or is large, since an offset skips or repeats items when rows are added before it and costs more
the further it reads; use an offset page when the caller needs page numbers or a total. In `sample/Sample.Core`, `ListRockets` and
`ListLaunchRecords` answer an offset page, with their page bounds validated, and every sample that hosts them carries the page: the
Minimal API and controller samples with the `Link` header, the proto-first gRPC sample as a page message of its own
(`ListRocketsResponse`), and the GraphQL sample as hand-written queries (`listRockets`), since the generators write mutations only.

### Validation

A request is validated by [LaunchPad's validation](../../concepts/validation/): mark it `[Validate]` and put rule attributes on its
members, or declare its rules in a `Validate` function. A request that fails validation is answered with the `UnprocessableEntity` case of its response and
never reaches its handler, so its response must be a union with that case:

```csharp
using Rocket.Surgery.LaunchPad.Validation.Rules;

public static partial class CreateRocket
{
    [Validate]
    public readonly record struct Request : IRequest<Result>
    {
        [NotEmpty, MinLength(10), MaxLength(30)]
        public string SerialNumber { get; init; }
    }

    public readonly union Result(Response, Conflict, UnprocessableEntity);
}
```

A request with rules whose response is not a union with an `UnprocessableEntity` case (or a `Problem` case, which can hold one) is
LPAD1045, an error: nothing could carry its failures. It doesn't matter where the rules are: on the request's members, in a `Validate`
function or a class validator, or on a class or an interface the request derives from, in another assembly too. Rules you add to a request of
another assembly are reported at the function. Such a request never reaches its handler either: when it has errors, sending it throws
`ValidationFailedException`, which every transport answers as a validation failure (over HTTP where the application calls
`UseExceptionHandler()`). That is also what happens for a validator only the
running application knows, such as an `IValidator<T>` you register yourself. A stream request has no response to answer with: its stream
throws `ValidationFailedException` when its first item is asked for, whatever its items are. A request with no response (an
`IRequest`) has none either, and sending one that has errors throws the same; give it a union response with `NoContent` as its value
case (`union Result(NoContent, UnprocessableEntity)`) to answer the failures as a case instead. Only errors reject a request: one that only
has warnings reaches its handler.

Nothing is registered by hand. Foundation writes these into the projects that need them, as [templates](../../concepts/templates/):

- `LaunchPadValidatorsJoint`, into each project that references the dependency injection abstractions. It registers the validators
  LaunchPad's analyzer wrote for the project's types, and those of the assemblies it references.
- `LaunchPadValidatorBehavior`, a Keryx behavior for every request and stream request, into each Keryx host. In Keryx's validation
  phase it runs the request's `IValidator<TRequest>` and, when the request has errors, answers the case without calling the handler,
  or throws `ValidationFailedException` for a stream and for a response without such a case. A request without a validator passes through.
- `LaunchPadNotificationValidatorBehavior`, a Keryx behavior for every notification, into each Keryx host. It runs the notification's
  `IValidator<TNotification>` before any handler. A publish has no response to carry the failures, so one of a notification that has
  errors throws `ValidationFailedException` and reaches no handler. A notification without a validator passes through.
- `LaunchPadValidationResultsJoint`, into each project that references Keryx. The behavior is generic and can't build a response union
  it doesn't know, so LaunchPad's analyzer writes an `IUnprocessableEntityResult<TResult>` for the response union of each request and
  registers them in `AddLaunchPadValidationResults()`, which this Joint calls.

`LaunchPadEnableValidation` set to `false` in a project leaves all of it out.

The case's `Errors` holds the failures by the path of the member (`Stages[2].Thrust` for a nested one, an empty path for the whole request),
each a `ValidationError` with its code, its message and the values the message was made with, in the order the rules ran. What the client sent
is not among those values: a rule that compares two members has the name of the other one. Every transport answers it like any other `UnprocessableEntity` case:

| Transport | A request that fails validation answers                                                                                                       |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------- |
| HTTP      | 422 problem details with `case: UnprocessableEntity` and `errors`, an object of path to an array of failures                                  |
| gRPC      | `InvalidArgument`, with `UnprocessableEntity` in the `case` trailer and the failures in `validation-failures-bin`                             |
| GraphQL   | one error with `extensions.code` `BAD_USER_INPUT`, `extensions.case` `UnprocessableEntity` and `extensions.errors`, the same object as HTTP's |

Over HTTP `errors` has this form for every request that is rejected as invalid: for a union response, for a stream or a request without a
response, whose `ValidationFailedException` the exception handler answers, and for the 400 of an `Invalid` case:

```json
{
    "status": 422,
    "case": "UnprocessableEntity",
    "errors": {
        "Name": [{ "code": "MinLength", "message": "Name must be at least 3 characters long", "arguments": { "Name": "Name", "Min": "3" } }],
        "Stages[2].Thrust": [{ "code": "GreaterThan", "message": "Thrust must be greater than 0", "arguments": { "Name": "Thrust", "Other": "0" } }]
    }
}
```

A failure that was thrown has no `case`. The OpenAPI document describes each of these answers, so a generated client reads the code of a
failure. Only a 400 that ASP.NET Core answers itself has ASP.NET Core's own form: for a value it can't read, such as a body that isn't JSON or
a route value that isn't a number, and in a hand-written `[ApiController]`.

Over gRPC `validation-failures-bin` is UTF-8 JSON, an array with an object for each failure of its `path`, `code`, `message` and `arguments`,
and the status detail lists the messages for a person to read. In GraphQL a rejected field is one error, however many failures it has. Both
answer a request whose failures are thrown (a stream, or a request without a response) in the same way as the case, and an `Invalid` or
`UnprocessableEntity` that a handler returns with `Errors` as well; `case` tells which of the two it is.

A rule that only warns is never among the failures. Its warning goes with the answer whether the request was accepted or rejected, for every
operation: in the `Validation-Notices` header over HTTP, the `validation-notices-bin` trailer over gRPC, and the `validationNotices` extension
of a GraphQL result. A GraphQL batch of variables has those of all its sets in its first result, and a deferred result or an event of a
subscription has none.

An answer lists 100 failures at most, and fewer where a header or a trailer has no room for them. A list that was cut ends with an entry of the
code `MoreFailures`. [Limits](../../concepts/validation/#limits) has the numbers and how to change them.

A handler that finds a problem validation can't state as a rule returns the same case itself:

```csharp
return new UnprocessableEntity("The rocket can't launch.") { Errors = new Dictionary<string, ValidationError[]> { ["Pad"] = [new("Taken", "The pad is taken")] } };
```

### Deprecating an operation

Mark the request `[Obsolete]` to deprecate its operation on every transport that exposes it. C# callers that name the request get the
compiler's warning, and callers over the wire are told too:

```csharp
public static class RenameRocket
{
    [Obsolete("Use EditRocket instead.")]
    public sealed record Request(Guid Id, string Name) : IRequest<RocketModel>;
}
```

| Transport | The deprecated operation                                                                                                |
| --------- | ----------------------------------------------------------------------------------------------------------------------- |
| HTTP      | `deprecated: true` in the OpenAPI document, and `Deprecated: Use EditRocket instead.` after the operation's description |
| GraphQL   | the field carries `@deprecated(reason: "Use EditRocket instead.")`, or `No longer supported.` without a message         |
| gRPC      | the rpc carries `option deprecated = true` in the `.proto` that `GetProto()` exports                                    |

`[Obsolete]` on a type the request is nested in (`RenameRocket`) deprecates it as well. The generated servers name the request without the
compiler's obsolete warnings. The host's `[Operation<T>]` names it too, and warns there like any other code of the application: suppress it
with `#pragma warning disable CS0618` around the attribute when the operation stays on purpose. The handler is the application's code as
well.

A deprecated operation keeps answering. When it stops is the application's decision, and LaunchPad sets no date of its own. An
application states it over HTTP with Asp.Versioning's sunset and deprecation policies, or for one operation with `[Deprecated]`. Both need
`Asp.Versioning.Http` in the server; an application that also references `Rocket.Surgery.LaunchPad.Hosting` gets
`LaunchPadApiVersioningJoint`, which turns on `ReportApiVersions`.

#### Version headers

Every generated endpoint of a versioned operation answers with the headers of its version, whether the version is in the path or in the
query string:

```csharp
builder.Services.AddApiVersioning(
    options =>
    {
        options.Policies.Deprecate(1.0)
               .Effective(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero))
               .Link("https://example.com/api/v1");
        options.Policies.Sunset("rockets", 1.0)
               .Effective(new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero))
               .Link("https://example.com/api/sunset");
    }
);
```

```http
HTTP/1.1 200 OK
api-supported-versions: 2.0
api-deprecated-versions: 1.0
Deprecation: @1798761600
Sunset: Wed, 30 Jun 2027 00:00:00 GMT
Link: <https://example.com/api/sunset>; rel="sunset", <https://example.com/api/v1>; rel="deprecation"
```

- A route whose version is in the path, the default, is mapped by routing alone, so Asp.Versioning never selects or rejects a request
  on it. The generated endpoint writes the headers itself, before the handler runs, so every answer carries them: an error case, a stream
  and a value that can't be bound as well. The one exception is a controller action whose arguments MVC can't bind: `[ApiController]`
  answers that 400 before the action runs.
- `api-supported-versions` and `api-deprecated-versions` list every version the generator knows for the host's group, on every host
  of the group. A version whose deprecation policy is in effect is listed as deprecated.
- A policy is looked up by the group's name and the version, then by the name alone, then by the version alone, as Asp.Versioning
  resolves its policies. `Sunset` and `Deprecation` are sent with their `Link` headers. As Asp.Versioning does, a deprecation that takes
  effect only after the sunset isn't sent.
- The headers follow `ReportApiVersions`: with it off, none of them is sent.
- On a host with `VersionInQueryString`, Asp.Versioning maps the endpoints and reports their versions and policies itself.

#### Dated deprecation of one operation

`[Deprecated]`, from `Rocket.Surgery.LaunchPad.Foundation`, gives one operation dates of its own:

```csharp
public static class RenameRocket
{
    [Obsolete("Use EditRocket instead.")]
    [Deprecated("2027-01-01", Sunset = "2027-07-01", Link = "https://example.com/rockets/rename")]
    public sealed record Request(Guid Id, string Name) : IRequest<RocketModel>;
}
```

```http
HTTP/1.1 200 OK
Deprecation: @1798761600
Sunset: Thu, 01 Jul 2027 00:00:00 GMT
Link: <https://example.com/rockets/rename>; rel="deprecation", <https://example.com/rockets/rename>; rel="sunset"
```

- Each date is a day, `yyyy-MM-dd`, read as midnight UTC. `Sunset` and `Link` are optional. The link is sent as `rel="deprecation"`, and as
  `rel="sunset"` too when there is a sunset.
- The request must also be `[Obsolete]` (LPAD1052), which keeps the operation deprecated in every contract. A date that isn't a day, or a
  sunset before the deprecation, is LPAD1053.
- The operation's own dates win over its version's policies, whether its version is in the path or in the query string: an operation
  with a `Sunset` of its own sends none of its version's `Sunset` and sunset link, and one with a date sends none of its version's
  `Deprecation` and deprecation link. They are sent whether or not `ReportApiVersions` is on, and on an operation with no version too.
- The OpenAPI operation states the dates as `x-deprecation-date` and `x-sunset-date`, and the link as its `externalDocs`. gRPC and GraphQL
  get only what `[Obsolete]` gives them.
- In a server without `Asp.Versioning.Http` the headers aren't sent, and LPAD1054 warns on each HTTP host that lists the operation.

### Audiences

Each operation of an HTTP host says who it is for with `Audience` on `[Operation<T>]`:

| `ApiAudience` | Who the operation is for                                                     |
| ------------- | ---------------------------------------------------------------------------- |
| `Private`     | The application's own front end, which is changed together with it.          |
| `Internal`    | Other teams of the same organization. An operation with no audience is this. |
| `Public`      | Partners and customers.                                                      |

The audience says how freely the operation can change, and it decides the OpenAPI document that describes the operation. One host can mix
audiences, so a public read and an internal write of the same resource sit side by side:

```csharp
[OperationHost(Version = "2.0")]
[Operation<GetRocket.Request>(Audience = ApiAudience.Public)]
[Operation<ListRockets.Request>(Audience = ApiAudience.Public)]
[Operation<EditRocket.Request>]
[Operation<RetireRocket.Request>(Audience = ApiAudience.Private)]
public static partial class RocketsEndpoints;
```

There is one document for each audience and version that has operations. Its name is the audience, with `-v` and the version after it when
the operation is versioned (the same version text as its path segment, see [API versions](#api-versions)): `private`, `internal` and `public`,
or `private-v2`, `internal-v2` and `public-v2.1`. The host above has `public-v2`, `internal-v2` and `private-v2`, served at
`/openapi/public-v2.json` and so on by `MapOpenApi()`, which `Rocket.Surgery.LaunchPad.Scalar` calls for you (see
[viewing the documents](#viewing-the-documents)). A document lists only its own operations, so a client generated from one sees only
that audience's operations, and a front end that calls private and public operations reads two documents.

The generated endpoint carries the document's name as its group name (`WithGroupName` on a Minimal API endpoint, `[ApiExplorerSettings]` on
an action). Foundation's `LaunchPadOpenApiDocumentsJoint` template, written into each project that references Microsoft.AspNetCore.OpenApi,
registers the documents of that project's operations (an application that doesn't build its host with `ConfigureDovetail()` calls
`AddLaunchPadOpenApiDocuments()` itself); a document the application registered itself with the same name is left as it is.
LaunchPad's OpenAPI transformers apply to every document. The default `v1` document stays, and lists the hand-written endpoints with no
group name, which are in no audience's document.

Every document is served in every environment. An audience is documentation: it authorizes nothing, and a private operation is exactly as
reachable as a public one. Nothing about it is checked: a public operation without a version builds without a warning, and an audience on a
gRPC or GraphQL host does nothing.

### OpenAPI documents

Generated endpoints describe themselves to ApiExplorer, so `AddOpenApi()` documents them like hand-written ones: the endpoint name is the
operation id, the XML summary and remarks (or `Summary` and `Description`) the summary and description, and every status the endpoint
answers is a response. An operation with `Policy`, `Roles` or `AuthenticationSchemes` (and without `AllowAnonymous`) also lists 401 and 403.

`Rocket.Surgery.LaunchPad.OpenApi` is what brings OpenAPI into an application. The LaunchPad SDK adds it to every ASP.NET Core application,
and to another project, such as a library, that references `Rocket.Surgery.LaunchPad.AspNetCore` or `Rocket.Surgery.LaunchPad.AspNetCore.Mvc` itself, as an operation
is described only where the project that declares its host references OpenAPI. A library that gets those packages through another one, or that
doesn't use the SDK, references `Rocket.Surgery.LaunchPad.OpenApi` itself: without it, its operations work and no document describes them, which
LPAD1061 warns about on each Minimal API and controller host. (A document of the same name that another project registers lists them, with only what ASP.NET Core finds by itself.) Set `LaunchPadEnableOpenApi` to `false` to have no OpenAPI, in the application
and in each library with hosts. That leaves the viewer out too, and in a library it turns the warning off, with or without the SDK.

When the server references Microsoft.AspNetCore.OpenApi, each endpoint also gets a generated operation transformer for what metadata can't
say. It is registered on the endpoint itself: `Map{Host}()` calls `AddOpenApiOperationTransformer`, and a controller action carries a
convention attribute that adds the same metadata to the action. The application registers nothing, and nothing is read by reflection when the
document is built.

- **Union cases.** Each error status of a union response is a `oneOf` of one schema per case, with a discriminator on `case`. A case's
  schema, `{Case}Problem` in the components, is the ProblemDetails with `case` (an enum of the case name) and the case's members:

    ```yaml
    RocketNotFoundProblem:
        allOf:
            - $ref: '#/components/schemas/ProblemDetails'
            - type: object
              required: [case]
              properties:
                  case: { type: string, enum: [RocketNotFound] }
                  id: { type: string, format: uuid }
    ```

    A 400 that the endpoint also answers for a value it can't bind is an `anyOf` of the cases and that problem, which has no case.

- **Created.** A `[Creates]` response's 201 has a `Location` header.
- **Accepted.** A `[Starts<T>]` response's 202 has a `Location` header, and a response with a `[RetryAfter]` member has a `Retry-After`
  header.
- **Deprecated.** The operation of an `[Obsolete]` request is `deprecated: true` (see [deprecating an operation](#deprecating-an-operation)).
- **Authorization.** The 401 has a `WWW-Authenticate` header, and the scopes of the request are
  [security requirements](../../concepts/authorization/#what-the-openapi-documents-say).
- **XML documentation.** The summaries of the request type, its response type and each union error case describe their schemas, and
  their properties' summaries describe the properties and the route, query and header parameters. A positional record's property without
  a summary of its own takes the record's `<param>` for it, so `/// <param name="Id">The rocket's id.</param>` is enough. LaunchPad's standard
  problem cases (`NotFound`, `Forbidden`, …) are described from their own documentation. A description something else already set (another
  transformer, `[Description]`) stays. Types from another project or package are documented when the build hands their XML file over: the
  base package's targets do it for project references and LaunchPad's packages; add a contracts package's file with
  `<AdditionalFiles Include="path/to/Contracts.xml" LaunchPadApiDocumentation="true" />`.
- **Validation rules.** The rule attributes on the request's members are read at compile time and written into the request body's
  schema or the route, query and header parameters:

    | Rule                                                                  | Schema                                       |
    | --------------------------------------------------------------------- | -------------------------------------------- |
    | `[NotNull]`                                                           | required, and not `null`                     |
    | `[NotEmpty]`                                                          | the same, and `minLength: 1` (`minItems: 1`) |
    | `[MinLength]`, `[MaxLength]`, `[Length]`                              | `minLength`/`maxLength` (items for a list)   |
    | `[InclusiveBetween]`, `[GreaterThanOrEqualTo]`, `[LessThanOrEqualTo]` | `minimum`/`maximum`                          |
    | `[ExclusiveBetween]`, `[GreaterThan]`, `[LessThan]`                   | `exclusiveMinimum`/`exclusiveMaximum`        |
    | `[Matches]`                                                           | `pattern`                                    |
    | `[EmailAddress]`                                                      | `format: email`                              |
    | `[Url]`                                                               | `format: uri`                                |

    A warning or information (`Severity`) doesn't reject the value and is left out, as are a comparison with another member (`Member`), a
    bound that is not a number, and rules a schema can't state (`[Must]`, `[ValidateWith]`, `[IsEnumName]`, `[PrecisionScale]`, `[Equal]`,
    `[NotEqual]`, `[Null]`, `[Empty]`). A pattern is written as ECMA-262 says it, and left out where it can't
    ([patterns](../../concepts/validation/#patterns)). The rules a `Validate` function declares reach the document through
    `Rocket.Surgery.LaunchPad.OpenApi`. The rules constrain the request type's schema in the
    components, so every operation that carries the type shows them. A member whose schema is a shared reference (a domain primitive) keeps it.

    A document accepts a little more than the rule in three places, which a schema can't say or says otherwise: `[NotEmpty]` refuses text of
    white space only, `[Url]` takes `http` and `https` addresses only, and a length counts UTF-16 characters, where a schema counts one for an emoji.

Domain primitives are described by the Primitives package's own transformer (see [domain primitives](../../concepts/domain-primitives/)). Generated endpoints
carry `GeneratedCodeAttribute` metadata with the tool `Rocket.Surgery.LaunchPad.Api`, and the rest of LaunchPad's transformers leave them alone.

#### Hand-written endpoints

`OpenApiJoint` in `Rocket.Surgery.LaunchPad.OpenApi` completes what ASP.NET Core says of a hand-written endpoint, and changes nothing the
server binds or answers with:

- **Parameters** keep the names the server binds, so `user_id` is `user_id`. A path parameter has the name its path has, also where the
  action's parameter differs in case, and one that no parameter of the endpoint binds is described as text.
- **Operation IDs**: a controller action without one gets the name of its action (`List`). Where a document has several of that name, the
  controller's name comes first (`RocketsList`, `CrewList`). An endpoint name or an ID of your own stays. An endpoint with several verbs has
  one name for all of them, so the first keeps it and the others get their verb after it (`Launch`, `LaunchPut`).
- **Media types**: MVC adds `text/plain` and the patch types to every action. They are left out where the endpoint has another media type,
  and stay where they are all it has.
- **Headers**: a declared 201 has the `Location` header and a declared 401 has `WWW-Authenticate`. A declared 403 has `WWW-Authenticate`
  only where the server sends it, which is where the endpoint has `RequireAccessOf` for a request whose rules name a scope. A header the
  application describes itself stays as it is.

### Viewing the documents

`Rocket.Surgery.LaunchPad.Scalar` serves the documents and the [Scalar](https://scalar.com) viewer for them, with no code of your own. Its
`ScalarJoint` runs after LaunchPad's `OpenApiJoint` and, once `ConfigureDovetail()` has built the `WebApplication`, maps
`/openapi/{documentName}.json` and the viewer at `/scalar`. The viewer offers every document the application registered: `v1`, and one for
each audience and version of its operations (`private`, `internal-v2`, `public-v2`, ...), whoever registered it. A document that lists no
endpoint comes last, so the viewer doesn't open on an empty `v1` where every operation is a generated one.

Both are served in every environment (ADR-0018): an API's description is no secret, its authorization is what protects it, and a front end
team needs the private document of the deployed application. An application that calls `app.MapOpenApi()` itself keeps its own mapping,
since the joint maps its endpoints after the application's.

The LaunchPad SDK adds the package to every ASP.NET Core application that hasn't turned OpenAPI off. An
application that doesn't want its documents published sets `LaunchPadEnableScalar` to `false` in its project and maps the documents it
chooses. Without the SDK, reference the package. It is native AOT compatible: it builds with `IsAotCompatible`, as Scalar.AspNetCore does,
so the trim and AOT analyzers check it, and `Sample.Minimal` references it.

#### Adding a document of another kind

The viewer finds the OpenAPI documents itself. A package that serves documents of another kind, or an application with a document of its
own, adds each one by registering an `ApiDocument` (`Rocket.Surgery.LaunchPad.AspNetCore`) with a title and a URL, and serves it:

```csharp
[DovetailExport]
public class EventDocumentsJoint : IServiceJoint
{
    public void Register(IDovetailContext context, IServiceCollection services) =>
        services.AddSingleton(new ApiDocument("internal events", "/asyncapi/internal.json"));
}
```

- **Order.** The documents come after the OpenAPI ones even when they were registered before them, so the document the viewer opens first
  doesn't change. Among themselves they are in the order they were registered.
- **Title.** An OpenAPI document is listed by its name. A document of another kind with the same name is an entry of its own, so give it a
  title that says what it is: the viewer accepts two entries with one title, and nobody could tell them apart.
- **URL.** A path is from the root of the application, and the viewer adds the path base the application runs under, as it does for the
  OpenAPI documents. An absolute `http` or `https` URL is used as it is; the browser fetches it, so the other site has to allow that
  (CORS).
- **Endpoint.** Call `ExcludeFromDescription()` on the endpoint that serves the document. Without it, the endpoint is itself listed as an
  operation in the application's OpenAPI documents.
- **Kind.** Scalar shows OpenAPI and AsyncAPI documents and reads which one it is from the document.
- **Links.** `/scalar/#internal-events` opens the viewer on the document (the title in lower case, with hyphens for spaces). Scalar's
  `/scalar/{documentName}` pages are for OpenAPI documents only.

`ApiDocument` is in the ASP.NET Core package, so whoever registers one needs no reference to the Scalar package. In an application without
the viewer the registration does nothing.

## Generating clients

The generators don't write clients. Each server describes itself in a standard format, and any client generator for that format works:

| Server      | Spec                                                                      | Client generators                                                    |
| ----------- | ------------------------------------------------------------------------- | -------------------------------------------------------------------- |
| Minimal API | OpenAPI: `AddOpenApi()` and `MapOpenApi()` (Microsoft.AspNetCore.OpenApi) | Kiota, Refitter (both through [Chirograph][chirograph]), …           |
| Controllers | OpenAPI, the same way                                                     | the same                                                             |
| gRPC        | `.proto`: `{Host}.GetProto()`                                             | Grpc.Tools (`<Protobuf GrpcServices="Client" />`), any protoc plugin |
| Proto-first | the `.proto` you wrote                                                    | the same                                                             |
| GraphQL     | SDL: HotChocolate serves it at `/graphql?sdl`                             | StrawberryShake, graphql-codegen, …                                  |

Write the spec at build or in CI, for example from a small console app or test that starts the server with `TestServer` and saves
the OpenAPI document of each [audience](#audiences) the client calls (`/openapi/public-v2.json`), `/graphql?sdl` and `GetProto()`, then point the client generator at the files. LaunchPad's own functional tests do that
(`foundation/test/Api/Functional/Clients`): a Kiota client (through [Chirograph][chirograph]), Grpc.Tools and StrawberryShake clients, generated
from the specs on every build. The sample tests generate Refitter clients through Chirograph straight from the sample servers' projects.

[chirograph]: https://rocketsurgeonsguild.github.io/Chirograph/

For an OpenAPI client, [Chirograph](https://rocketsurgeonsguild.github.io/Chirograph/) is an MSBuild SDK that generates a Kiota or
Refitter client at build, from a document file, a URL or a server project in the same build, with an `Add<ClientName>()` registration
and a joint that calls it, so a host built with `ConfigureDovetail()` resolves the client. Every
[LaunchPad SDK](../../concepts/launchpad-sdk/#http-clients-from-openapi) chains it, so a LaunchPad application only declares the client:

```xml
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk">
  <ItemGroup>
    <OpenApiClient Include="../Rockets.Api/Rockets.Api.csproj" DocumentName="public-v1" Generator="Refitter" ClientName="RocketsClient" />
  </ItemGroup>
</Project>
```

A server project writes one document for each [audience](#audiences) and version (and the default `v1`), so `DocumentName` names the one
the client is generated from.

A project without a LaunchPad SDK applies Chirograph itself, with `<Sdk Name="Chirograph" />` and its version pinned under
`msbuild-sdks` in `global.json`, as LaunchPad's own tests do.

Things to know:

- **Nested request types.** Microsoft.AspNetCore.OpenApi names a schema after the type's simple name, so `GetRocket.Request` and
  `CreateRocket.Request` would both be `Request`. LaunchPad's OpenAPI joint (Rocket.Surgery.LaunchPad.OpenApi) names them with their
  container (`CreateRocketRequest`); an application that calls `AddOpenApi()` itself does the same:

    ```csharp
    builder.Services.AddOpenApi(options => options.CreateSchemaReferenceId = type =>
        type.Type.DeclaringType is { } outer && !type.Type.IsGenericType
            ? outer.Name + type.Type.Name
            : OpenApiOptions.CreateDefaultSchemaReferenceId(type));
    ```

- **Streams.** OpenAPI documents a stream as `application/x-ndjson`, which most generated clients don't read: they expect one JSON array.
  Read the response yourself, one JSON item per line.
- **Struct requests.** System.Text.Json builds a struct through its parameterless constructor, so OpenAPI doesn't mark its positional members
  required the way it does a record class's. Add `[Required]` to keep generated clients non-nullable.
- **StrawberryShake** declares a local named `request` in each generated operation, so a variable named `$request` doesn't compile (CS0136).
  Name the variable something else: `mutation CreateRocket($rocket: CreateRocketRequest!) { createRocket(request: $rocket) { id } }`.

## The mediator

The generators dispatch through [Keryx](https://github.com/RocketSurgeonsGuild/Keryx) (package `Keryx`, namespace `Keryx`), and only
through Keryx. A host in a project that doesn't reference it is LPAD1002.

| A request implements    | It answers                                | The server calls |
| ----------------------- | ----------------------------------------- | ---------------- |
| `IRequest<TResponse>`   | one response                              | `ISender.Send`   |
| `IRequest`              | nothing                                   | `ISender.Send`   |
| `IStreamRequest<TItem>` | a stream, as an `IAsyncEnumerable<TItem>` | `ISender.Stream` |

A type listed on a host that implements none of them is LPAD1001. The response always comes from the interface: `[ApiOperation]` has no
`Response`.

Keryx has no handler interfaces. A handler is a `private` method named `Handle` on a `partial` class, in the same assembly as its request,
and a class has one handler. LaunchPad's samples nest an instance handler class beside its request, with the services it needs as
constructor parameters:

```csharp
public static partial class CreateRocket
{
    public sealed record Request(string Name) : IRequest<Result>;

    public readonly union Result(Response, Conflict);

    public sealed partial class CreateRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            // ...
        }
    }
}
```

A request that is a class or a record is `sealed`; a `readonly record struct` works too. A stream handler returns an
`IAsyncEnumerable<TItem>`.

Keryx generates the mediator (`IMediator`, `ISender`, `IPublisher`) and its `AddKeryx()` registration only into a **Keryx host**: an
executable or a test project, or a project that sets the `KeryxHost` MSBuild property. The host's mediator covers the handlers of the
projects it references. Foundation writes a Joint, `LaunchPadKeryxJoint`, into each Keryx host as a
[template](../../concepts/templates/), and it calls `AddKeryx()`, so an application registers nothing itself. That template is temporary:
[Dovetail#520](https://github.com/RocketSurgeonsGuild/Dovetail/issues/520) asks Dovetail to ship the Joint.

## Patch operations

A patch operation's request carries only the changes to another operation's request: it implements `IPropertyTracking<TRequest>`, and
the property tracking generator gives it an `Assigned<T>` member for each property of `TRequest` and an `ApplyChanges` method. The rest of
its handler is a generated helper. Write the handler class as a `partial` class of its own (Keryx has one handler per class) with a Keryx
`ISender` (an `IMediator` is one) among its constructor parameters, fields or properties, call `HandlePatch` from `Handle`, and implement
`GetRequest`, which loads the current request:

```csharp
public readonly partial record struct PatchRequest : IRequest<Result>, IPropertyTracking<Request>
{
    public RocketId Id { get; init; }
}

public sealed partial class PatchRocketHandler(RocketDbContext dbContext, ISender sender)
{
    private ValueTask<Result> Handle(PatchRequest request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

    private partial async ValueTask<Request> GetRequest(PatchRequest request, CancellationToken cancellationToken) =>
        MapRequest(await dbContext.Rockets.SingleAsync(z => z.Id == request.Id, cancellationToken));
}
```

The generator declares the partial `GetRequest` and writes `HandlePatch`, which applies the patch to the request `GetRequest` returns and
sends the result through the sender, so the full request goes through Keryx's behaviors, validation among them, like any other.
`HandlePatch` has `GetRequest`'s parameters and task type (`Task` or `ValueTask`) and answers the full request's response. The generator
doesn't write `Handle`: Keryx finds a handler by the `Handle` method in your source, and one generator can't see what another writes.

| ID       | The handler                                                                                                   |
| -------- | ------------------------------------------------------------------------------------------------------------- |
| LPAD1025 | has no constructor parameter, field or property that is a Keryx `ISender`                                     |
| LPAD1026 | is nested in a type that isn't `partial`                                                                      |
| LPAD1027 | has a `GetRequest` that doesn't return `Task<TRequest>` or `ValueTask<TRequest>`                              |
| LPAD1029 | patches a type that isn't a Keryx request with a response, so there is nothing to send the patched request as |

### Entity tags on a patch

A patch is protected by the same entity tag as the operation it patches. Give the patch request an `[IfMatch]` member, which the HTTP
servers read from `If-Match` as for any request, and `HandlePatch` copies it to the `[IfMatch]` member of the full request after
`GetRequest` returns and before sending it. The full request's handler then checks the entity tag and answers `PreconditionFailed` (412)
for PUT and PATCH alike:

```csharp
public static partial class RenameRocket
{
    public readonly record struct Request(Guid Id, string Name, [property: IfMatch] string? IfMatch) : IRequest<Result>;

    public readonly partial record struct PatchRequest(Guid Id) : IRequest<Result>, IPropertyTracking<Request>
    {
        [IfMatch] public string? IfMatch { get; init; }
    }

    public sealed partial class PatchHandler(RocketDbContext dbContext, ISender sender)
    {
        private ValueTask<Result> Handle(PatchRequest request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

        private partial async ValueTask<Request> GetRequest(PatchRequest request, CancellationToken cancellationToken) =>
            MapRequest(await dbContext.Rockets.SingleAsync(z => z.Id == request.Id, cancellationToken));
    }
}
```

Give the two members the same name: the property tracking generator then leaves the full request's member out of the patch's tracked
members, so the body doesn't carry an entity tag besides the header. The patch's value always replaces the one `GetRequest` loaded, so
the two follow one rule, for value and reference types alike: a full request whose member isn't nullable requires If-Match, and the
patch's member must not be nullable either, so PATCH answers 428 without the header as PUT does. A nullable patch member copied to one
that isn't is LPAD1050. Where both are nullable, a patch sent without `If-Match` sends the full request with a null entity tag, and its
handler skips the check. A full request whose member is nullable may take the entity tag from a patch whose member isn't.
Where the full request takes a list of entity tags, declare the patch's member as a list too, or it is LPAD1050.
The full request's member is set with `with` on a record or a struct, and assigned on a class, which then needs a setter that isn't `init`
only.

| ID       | The patch request                                                                                                                                                                |
| -------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| LPAD1050 | has an `[IfMatch]` member, but the request it patches has no `[IfMatch]` member of the same type that `HandlePatch` can set, or has one that isn't nullable where the patch's is |

`GetRequest` returns a request, so it can't answer an error case. When the entity can be missing and the operation answers a union, leave
`GetRequest` out and write the whole handler; the generator writes nothing for a class without a `GetRequest`:

```csharp
public sealed partial class PatchRocketHandler(RocketDbContext dbContext, ISender sender)
{
    private async ValueTask<Result> Handle(PatchRequest request, CancellationToken cancellationToken)
    {
        if (await dbContext.Rockets.FindAsync([request.Id], cancellationToken) is not { } rocket) return new NotFound($"Rocket {request.Id} was not found");
        return await sender.Send(request.ApplyChanges(MapRequest(rocket)), cancellationToken);
    }
}
```

The patch request and the request it patches can be classes, records, record structs or readonly record structs. On a readonly struct the
tracking members are `init` only and an unset one, `default` included, reads as unassigned; `ApplyChanges` leaves the patch as it is, and
`ResetChanges()` returns a reset copy instead of changing it.

## Mutable view models

A form edits its model a field at a time, which a readonly request can't be. Mark a `partial` class with `[Mutable<T>]` (or
`[Mutable(typeof(T))]`) and the generator makes it a mutable view model of `T`, the way `[InheritFrom]` copies a type onto the class it
marks: a settable property for each of `T`'s properties, a `From(value)` that copies a value into it and a `ToImmutable()` that makes the
value from it, through `T`'s constructor and its `init` or `set` members, and an implicit conversion each way that does the same. `T` can be
a class, a record, a record struct or a readonly record struct, in the same assembly or another one. The view model and the types that
contain it must be `partial` (LPAD0001); its name, namespace and accessibility are yours.

```csharp
public static partial class CreateRocket
{
    [Validate]
    public readonly record struct Request : IRequest<Result>
    {
        [NotEmpty, MinLength(10), MaxLength(30)]
        public string SerialNumber { get; init; }

        [IsInEnum]
        public RocketType Type { get; init; }
    }

    [Mutable<Request>]
    public partial class RequestViewModel;
}
```

A Blazor `EditForm` binds to `CreateRocket.RequestViewModel`, assigned from a request (`Model = request;`), and sends
`Model.ToImmutable()`; a generic method such as `Send` infers the view model's type and doesn't convert it. LaunchPad's validation
writes the view model's validator, which validates the value the view model makes with the request's validator and one field at a time
with the request's rules, so `LaunchPadValidator` (`Rocket.Surgery.LaunchPad.Validation.Blazor`) applies the request's own rules to the
form, and the failures go to the view model's properties of the same name. A property the view model declares itself isn't
generated, and `From` and `ToImmutable()` use it, so it can set a default or add attributes for the form. A class is the view model of one
type; for another view model of the same type, declare another class.

## Native AOT

Generated Minimal API endpoints don't rely on the Request Delegate Generator (which can't see generated code): they parse route, query and
header values, read the body and write the result through the application's `JsonTypeInfo`. Types its referenced assemblies declare are in
the [generated JSON context](../json-and-native-aot/#the-generated-json-context); for the rest, JIT or native AOT, the application supplies a
`JsonSerializerContext`:

```csharp
builder.Services.AddJsonTypeInfoResolver(RocketsJsonContext.Default);
// or, without LaunchPad's SystemTextJsonJoint:
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, RocketsJsonContext.Default));
```

LaunchPad's nested `X.Request` types share a simple name, so each `[JsonSerializable]` entry needs its own `TypeInfoPropertyName`; without it,
SYSLIB1031 silently skips the type. LPAD1030 names each body and response type (and each form an endpoint maps to an object) no context in the project or its references declares, or
reaches through its properties and collections, in every project, JIT or native AOT: LaunchPad serializes only through JSON contexts in
both. Set `LaunchPadApiRequireJsonContext` to `false` to turn it off. Its code fix writes the missing entries, each with a `TypeInfoPropertyName`, onto the
project's own context, or creates one beside the host when the project has none (chain a created context in yourself). LPAD1030 also
checks the [Minimal API endpoints you write yourself](../json-and-native-aot/#minimal-api-endpoints-you-write), and LPAD1055 is the same
check for the actions of [your own controllers](../json-and-native-aot/#controllers). See [JSON and native AOT](../json-and-native-aot/). In an AOT application, `Configure{Operation}` receives an `IEndpointConventionBuilder`, and endpoint
filters don't apply. `foundation/test/Api/Aot` publishes such a server with `PublishAot` and checks it with a round trip over HTTP.

## Diagnostics

| ID       | Severity | Meaning                                                                                                    |
| -------- | -------- | ---------------------------------------------------------------------------------------------------------- |
| LPAD1001 | Error    | The type isn't a Keryx request: it implements none of `IRequest<T>`, `IRequest`, `IStreamRequest<T>`.      |
| LPAD1002 | Error    | The host's project doesn't reference Keryx.                                                                |
| LPAD1003 | Error    | A route token has no matching member.                                                                      |
| LPAD1004 | Error    | An `[ApiRoute]` member isn't in the route.                                                                 |
| LPAD1005 | Error    | A complex member is bound from the route or query string.                                                  |
| LPAD1006 | Error    | The request can't be built from the bound values.                                                          |
| LPAD1007 | Error    | A route, query or header member isn't parsable.                                                            |
| LPAD1008 | Error    | Two operations share a verb and route.                                                                     |
| LPAD1009 | Error    | A GraphQL field is declared on two mutation hosts.                                                         |
| LPAD1010 | Error    | The host isn't `partial` (Minimal API: `static partial`). Has a code fix.                                  |
| LPAD1014 | Warning  | A gRPC request or response has no `[DataContract]` or `[ProtoContract]`.                                   |
| LPAD1015 | Warning  | A stream operation on a GraphQL host is skipped.                                                           |
| LPAD1017 | Error    | The host's transport can't be inferred, or its library isn't referenced.                                   |
| LPAD1019 | Error    | A query operation is listed on a mutation host.                                                            |
| LPAD1020 | Error    | An `Input` type has no parameterless `Create()` returning the request.                                     |
| LPAD1021 | Warning  | An `[OperationHost]` setting doesn't apply to the host's transport.                                        |
| LPAD1023 | Warning  | A `[Creates]` or `[Starts<T>]` response has no reachable location target; it answers without a `Location`. |
| LPAD1024 | Warning  | A host with `VersionInQueryString` lacks the Asp.Versioning package for its transport.                     |
| LPAD1025 | Error    | A patch handler has no constructor parameter, field or property that is a Keryx `ISender`.                 |
| LPAD1026 | Error    | A patch handler is nested in a type that isn't `partial`.                                                  |
| LPAD1027 | Error    | A patch handler's `GetRequest` doesn't return `Task<TRequest>` or `ValueTask<TRequest>`.                   |
| LPAD1028 | Error    | A union has a case besides its value case that has no status: no name rule and no `[ApiError]`.            |
| LPAD1029 | Error    | A patch handler patches a type that isn't a Keryx request with a response.                                 |
| LPAD1030 | Warning  | A Minimal API body or response type, or a form mapped to an object, no `JsonSerializerContext` declares.   |
| LPAD1040 | Error    | A proto-first host lists an operation its service base has no rpc for.                                     |
| LPAD1041 | Error    | A proto-first host is in a project that doesn't reference ZeroAlloc.Mapping.                               |
| LPAD1042 | Error    | An operation doesn't fit its rpc: unary to unary, stream to server streaming.                              |
| LPAD1043 | Error    | A mapping a proto-first operation needs isn't declared; the message names the `[Map]` to add.              |
| LPAD1044 | Error    | A mapping to a proto message has no update-in-place form, so the message would stay empty.                 |
| LPAD1045 | Error    | The response of a request with rules isn't a union with an `UnprocessableEntity` (or `Problem`) case.      |
| LPAD1046 | Error    | An `[ETag]` or `[IfMatch]` member has a type no entity tag, or list of them for `[IfMatch]`, is read as.   |
| LPAD1047 | Error    | A response is marked both `[Starts<T>]` and `[Creates]`.                                                   |
| LPAD1048 | Error    | A `[RetryAfter]` member is neither a whole number of seconds nor a `TimeSpan`.                             |
| LPAD1049 | Error    | An `[IdempotencyKey]` member isn't a string.                                                               |
| LPAD1050 | Error    | A patch request's `[IfMatch]` member has no `[IfMatch]` member of its type on the request it patches.      |
| LPAD1051 | Error    | An `[IdempotencyKey]` request's response can't carry `UnprocessableEntity` and `Conflict`.                 |
| LPAD1052 | Error    | A request with `[Deprecated]` isn't `[Obsolete]`.                                                          |
| LPAD1053 | Error    | A `[Deprecated]` date isn't a day (`yyyy-MM-dd`), or its sunset comes before its deprecation.              |
| LPAD1054 | Warning  | A `[Deprecated]` request is on an HTTP host whose server doesn't reference `Asp.Versioning.Http`.          |
| LPAD1055 | Warning  | No JSON context declares a body or response type of a hand-written controller's action.                    |
| LPAD1056 | Error    | An operation sets `AuthenticationSchemes` on a GraphQL host, which can't enforce it.                       |
| LPAD1057 | Error    | An operation sets `Policy`, `Roles` or `AuthenticationSchemes`, but it or its host allows anyone.          |
| LPAD1058 | Error    | An attribute on a host's class limits who may call it, but its transport never reads it.                   |
| LPAD1059 | Error    | An authorization setting is blank, or it, a route, an audience or a header's name can't be read.           |
| LPAD1060 | Error    | An operation or its host allows anyone, but its request has an access rule.                                |
| LPAD1061 | Warning  | A library with a Minimal API or controller host doesn't reference OpenAPI, so no document describes it.    |

LPAD1011, LPAD1012, LPAD1013, LPAD1018 and LPAD1022 belonged to the generated clients, which were removed, and LPAD1016 to the support for
other mediators. The IDs aren't reused.

## Limitations

- The generators don't configure Asp.Versioning's reader: a host with `VersionInQueryString` is read from the `api-version` query string
  unless you configure it.
- Keryx is the only mediator. An application on another mediator library moves its requests and handlers to Keryx to use the generators.
