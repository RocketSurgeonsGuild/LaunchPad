---
title: Migrating to 2.0
description: What changes for an application that moves from LaunchPad 1.8.8 to 2.0.1, and what to do about each change.
---

LaunchPad 2.0 is a rebuild. Its wiring is made of Dovetail [Joints](../../concepts/joints/) instead of conventions, its packages are
chosen by the [LaunchPad SDK](../../concepts/launchpad-sdk/), its mediator is Keryx, and its operations answer errors with union responses.
This page takes an application from **1.8.8**, the last 1.x release, to **2.0.1**, the first stable 2.0 release. Each section says what
changed and what to do about it.

There is no 2.0.0. The `2.0.1-beta.1` to `2.0.1-beta.51` prereleases on nuget.org were built from the 1.x code before the rebuild, so
2.0.1 is not a later build of them: migrate from them as from 1.8.8.

The reasons behind the larger changes are recorded as architecture decision records (ADRs) in
[`docs/adr`](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/main/docs/adr), linked from each section.

## In short

1. Move every project to .NET 11.
2. Apply a [LaunchPad SDK](../../concepts/launchpad-sdk/) and let it choose the LaunchPad packages; remove the packages that are gone.
3. Rewrite each convention as a Joint and build the host with `ConfigureDovetail()`.
4. Move the requests and handlers from MediatR to Keryx.
5. Return union responses instead of throwing from operations that answer once.
6. Declare each HTTP, gRPC and GraphQL server as an operation host.
7. Rewrite FluentValidation validators as LaunchPad validation rules.
8. Give LaunchPad a JSON context for every type that crosses the wire, and drop Newtonsoft.Json.
9. Then work through the changes callers see: [routes](#api-versions-are-in-the-url), [OpenAPI documents](#each-audience-has-its-own-openapi-document),
   [gRPC statuses](#a-precondition-failure-is-aborted-over-grpc) and [list operations](#list-operations-answer-pages).

## .NET 11 only

LaunchPad 2.0 targets `net11.0` and later, and every `Rocket.Surgery.LaunchPad.*` library ships `net11.0` assets only
([ADR-0010](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0010-net11-only-and-native-unions.md)). 1.8.8 also
targeted .NET Standard and older .NET versions.

- Target `net11.0` (or later) and build with the .NET 11 SDK. A project on an older framework that applies a LaunchPad SDK stops with
  `LPADSDK0001`, which names the minimum.
- C# 15 is available everywhere, and LaunchPad uses it: [union responses](#errors-are-union-cases-not-exceptions) are native `union`
  declarations.
- A library of operations references Foundation for the standard error cases, so it moves to .NET 11 too.

## Joints replace conventions

LaunchPad 1.x wired applications with `Rocket.Surgery.Conventions`. 2.0 is built on Dovetail, which finds the application's Joints and
those of its references at build time and writes the code that applies them, and on Specular for assembly scanning
([ADR-0001](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0001-joints-replace-conventions.md)). No LaunchPad package
references `Rocket.Surgery.Conventions`, `Rocket.Surgery.Hosting` or `Rocket.Surgery.Web.Hosting` any more, and a convention written for
1.x is not applied.

Build the host with `ConfigureDovetail()`, which is generated into the application for its [host model](../../concepts/host-models/):

```csharp
// 1.x
var builder = WebApplication.CreateBuilder(args).ConfigureRocketSurgery(Imports.GetConventions);
var app = builder.Build();

// 1.x, generic host
await Host.CreateDefaultBuilder(args).LaunchWith(RocketBooster.For(Imports.GetConventions)).RunAsync();

// 2.0
var app = await WebApplication.CreateBuilder(args).ConfigureDovetail();
using var host = await Host.CreateApplicationBuilder(args).ConfigureDovetail();
```

`ConfigureDovetail()` runs every Joint and builds the host, so it takes the place of `Build()`. `[assembly: ImportConventions]` and
the generated `Imports` class are gone; there is nothing to import.

Rewrite each convention as a Joint:

| 1.x                                                      | 2.0                                                                     |
| -------------------------------------------------------- | ----------------------------------------------------------------------- |
| `[ExportConvention]`                                     | `[DovetailExport]` (`Joinery.Dovetail.Attributes`)                      |
| `IServiceConvention`                                     | `IServiceJoint` (`Joinery.Dovetail.Joints`)                             |
| `Register(IConventionContext, IConfiguration, services)` | `Register(IDovetailContext context, IServiceCollection services)`       |
| the `IConfiguration` parameter                           | `context.Get<IConfiguration>()`                                         |
| `ISerilogConvention`                                     | `ISerilogJoint` (`Joinery.Dovetail.Serilog`)                            |
| `[LiveConvention]`                                       | `[LiveJoint]`                                                           |
| a convention's options                                   | an `ISetupJoint` that puts defaults in the context (`context.GetOrAdd`) |

```csharp
// 1.x
[ExportConvention]
internal class DataConvention : IServiceConvention
{
    public void Register(IConventionContext context, IConfiguration configuration, IServiceCollection services) =>
        services.AddDbContextPool<RocketDbContext>(x => x.UseSqlite(configuration.GetConnectionString("Rockets")));
}

// 2.0
[DovetailExport]
internal class DataJoint : IServiceJoint
{
    public void Register(IDovetailContext context, IServiceCollection services) =>
        services.AddDbContextPool<RocketDbContext>(x => x.UseSqlite(context.Get<IConfiguration>()?.GetConnectionString("Rockets")));
}
```

See [Joints](../../concepts/joints/) and [Writing a Joint](../writing-a-joint/), and Dovetail's
[Defining Joints](https://rocketsurgeonsguild.github.io/Dovetail/concepts/defining-joints/) for the other Joint interfaces and ordering.

Some of LaunchPad's own wiring is no longer in a package: the logging, telemetry, health check and mediator Joints are
[templates](../../concepts/templates/), written into the application only when it references the libraries they use.

## The LaunchPad SDK chooses the packages

In 1.x an application referenced each LaunchPad package itself. In 2.0 it applies a [LaunchPad SDK](../../concepts/launchpad-sdk/) in
place of the Microsoft SDK it names, and the SDK adds the LaunchPad and Dovetail packages that match its host model and the libraries it
references directly:

```xml
<!-- 1.x -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <PackageReference Include="Rocket.Surgery.LaunchPad.AspNetCore" Version="1.8.8" />
    <PackageReference Include="Rocket.Surgery.LaunchPad.Serilog" Version="1.8.8" />
    <PackageReference Include="Rocket.Surgery.LaunchPad.Telemetry" Version="1.8.8" />
  </ItemGroup>
</Project>

<!-- 2.0 -->
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk.Web/2.0.1">
</Project>
```

- Each Microsoft SDK has a **mirror**: `Rocket.Surgery.LaunchPad.Sdk.Web`, `.Worker`, `.Razor`, `.BlazorWebAssembly`, `.WebAssembly` and
  `.WindowsDesktop`. A project that keeps `Microsoft.NET.Sdk` adds `<Sdk Name="Rocket.Surgery.LaunchPad.Sdk" Version="2.0.1" />`, and a
  repository can apply it once in `Directory.Build.props`. See [Which SDK do I use](../../concepts/launchpad-sdk/#which-sdk-do-i-use).
- Remove the `Rocket.Surgery.LaunchPad.*` package references the SDK now adds; a direct reference to one of them still works.
- `LaunchPadEnable<Tech>=false` leaves a technology out. See [Choosing integration packages](../choosing-packages/).
- An application can still reference the packages without the SDK; it then applies `Joinery.Dovetail` itself.

## Package map

Every 1.x package that is gone, and what takes its place. nuget.org marks each of these as deprecated, pointing to the package in the
second column.

| 1.x package (`Rocket.Surgery.LaunchPad.`) | In 2.0                                                                                                                                                                  |
| ----------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Telemetry`                               | `Hosting`: its OpenTelemetry [templates](../../concepts/templates/#the-hosting-templates) turn on each instrumentation and the OTLP exporter the application references |
| `Serilog`                                 | `Hosting`: its Serilog templates turn on each sink and enricher the application references                                                                              |
| `Web.Hosting`                             | `Rocket.Surgery.LaunchPad.Sdk.Web`, which adds `Hosting` and `AspNetCore`                                                                                               |
| `WebAssembly.Hosting` (2.0.1-beta only)   | `Hosting`, whose WebAssembly templates a `Rocket.Surgery.LaunchPad.Sdk.BlazorWebAssembly` application gets                                                              |
| `AspNetCore.Blazor`                       | `Validation.Blazor` (form validation with [LaunchPad's validation](#launchpad-owns-validation))                                                                         |
| `AspNetCore.FluentValidation.OpenApi`     | `OpenApi`, which writes the rules into the OpenAPI schemas                                                                                                              |
| `AspNetCore.Spatial`                      | `Spatial`                                                                                                                                                               |
| `Spatial.NewtonsoftJson`                  | `Spatial`, with System.Text.Json                                                                                                                                        |
| `StrawberryShake.Spatial`                 | `Spatial.StrawberryShake`, with the namespace of that name and `SpatialStrawberryShakeJoint` as its joint                                                               |
| `Foundation.NewtonsoftJson`               | None: [System.Text.Json only](#json-without-reflection)                                                                                                                 |
| `AspNetCore.NewtonsoftJson`               | None                                                                                                                                                                    |
| `Mapping`                                 | None: [AutoMapper is no longer supported](#automapper-and-azure-functions-are-gone)                                                                                     |
| `Mapping.NewtonsoftJson`                  | None                                                                                                                                                                    |
| `Functions`                               | None: [Azure Functions are no longer supported](#automapper-and-azure-functions-are-gone)                                                                               |
| `EntityFramework`                         | None: [write the two settings of `LpContext` yourself](#types-that-are-gone)                                                                                            |
| `Metadata`                                | None: build information comes from `Rocket.Surgery.Build.Information`                                                                                                   |
| `Testing`                                 | None: [see testing](#testing)                                                                                                                                           |
| `AspNetCore.Testing`                      | None: [see testing](#testing)                                                                                                                                           |

These keep their ID: `Foundation`, `Hosting`, `AspNetCore`, `Grpc`, `HotChocolate`, `StrawberryShake`, `Spatial`
and `Analyzers`. Each changed with the rest of 2.0, and `Spatial` is not deprecated.

`Primitives` also keeps its ID, but it is a different package. The `2.0.1-beta` builds of it held core types (the problem details
exceptions, NodaTime JSON support, options helpers); those are now in `Foundation` and `NodaTime`. The 2.0 `Primitives` is the
[domain primitives](#domain-primitives) package.

New in 2.0:

- `AspNetCore.Mvc`: the MVC filters, for applications that use controllers.
- `NodaTime`, `NodaTime.HotChocolate` and `NodaTime.StrawberryShake`: [NodaTime support moved out of Foundation](#nodatime-is-a-package-of-its-own).
- `Primitives.Analyzers`: the generator and analyzers of `Primitives`.
- `Scalar`: the OpenAPI documents and the Scalar viewer.
- `Validation.AspNetCore`, `Validation.Blazor`, `Validation.Grpc` and `Validation.HotChocolate`: the transports of LaunchPad's validation.
- `Sdk`, `Sdk.Console`, `Sdk.Web`, `Sdk.Worker`, `Sdk.Razor`, `Sdk.BlazorWebAssembly`, `Sdk.WebAssembly` and `Sdk.WindowsDesktop`: the
  [LaunchPad SDKs](../../concepts/launchpad-sdk/).

[Integration packages](../../concepts/integration-packages/) lists what the SDK adds for each technology
([ADR-0002](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0002-package-per-integration.md)).

## Keryx is the mediator

LaunchPad 2.0 supports one mediator, [Keryx](https://github.com/RocketSurgeonsGuild/Keryx), and no longer supports MediatR
([ADR-0009](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0009-drop-mediatr-support.md),
[ADR-0012](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0012-keryx-is-the-mediator.md)). The API generators, the
validation behavior and the JSON context manifest all work with Keryx requests, and a server in a project that doesn't reference Keryx is
LPAD1002.

| MediatR (1.x)                                | Keryx (2.0)                                                                                |
| -------------------------------------------- | ------------------------------------------------------------------------------------------ |
| `IRequest<TResponse>`                        | `Keryx.IRequest<TResponse>`                                                                |
| `IRequest` (answers `Unit`)                  | `Keryx.IRequest`, which answers nothing; a union's value case for nothing is `NoContent`   |
| `IStreamRequest<T>`                          | `Keryx.IStreamRequest<T>`                                                                  |
| `IRequestHandler<TRequest, TResponse>` class | a `private` `Handle` method on a `partial` class, one per class, in the request's assembly |
| `Task<TResponse> Handle(...)`                | `ValueTask<TResponse> Handle(...)`                                                         |
| `IMediator.Send`, `IMediator.CreateStream`   | `ISender.Send`, `ISender.Stream`                                                           |
| `services.AddMediatR(...)`                   | nothing: `LaunchPadKeryxJoint` calls `AddKeryx()` in each Keryx host                       |
| `IPipelineBehavior<,>`                       | a Keryx behavior                                                                           |

```csharp
// 1.x
public static class GetRocket
{
    public record Request : IRequest<RocketModel> { public RocketId Id { get; set; } }

    private class Handler(RocketDbContext dbContext, IMapper mapper) : IRequestHandler<Request, RocketModel>
    {
        public async Task<RocketModel> Handle(Request request, CancellationToken cancellationToken) =>
            mapper.Map<RocketModel>(await dbContext.Rockets.FindAsync([request.Id], cancellationToken) ?? throw new NotFoundException());
    }
}

// 2.0
public static partial class GetRocket
{
    public sealed record Request(RocketId Id) : IRequest<Result>;

    public readonly union Result(RocketModel, NotFound);

    public sealed partial class GetRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken) =>
            await dbContext.Rockets.FindAsync([request.Id], cancellationToken) is { } rocket
                ? rocket.ToModel()
                : new NotFound($"Rocket {request.Id} was not found");
    }
}
```

Keryx generates the mediator and `AddKeryx()` only into a **Keryx host**: an executable or test project, or a project that sets
`<KeryxHost>true</KeryxHost>`. A library of requests and handlers needs nothing more. See [The mediator](../api-generators/#the-mediator).

## Errors are union cases, not exceptions

In 1.x a handler threw `NotFoundException`, `NotAuthorizedException` or `RequestFailedException`, and LaunchPad's filters turned the
exception into problem details. In 2.0 an operation that answers once reports a failure by returning an **error case** of its
[union response](../api-generators/#union-responses), and each transport answers that case in its own error shape: problem details over
HTTP, a status with the case in the trailers over gRPC, an error with its code over GraphQL
([ADR-0006](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0006-union-responses-over-every-transport.md)).

- Declare the response as a native C# 15 union of the value case and the error cases,
  `public readonly union Result(RocketModel, NotFound, UnprocessableEntity);`
  ([ADR-0010](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0010-net11-only-and-native-unions.md)).
- Foundation has the standard error cases: `NotFound`, `Invalid`, `UnprocessableEntity`, `Unauthorized`, `Forbidden`, `Conflict` and
  `PreconditionFailed`, and their base `Problem`. A case of your own gets its status from its name or from `[ApiError]`.
- Return the case where 1.x threw: `throw new NotFoundException()` becomes `return new NotFound("...")`, and a `NotAuthorizedException`
  becomes `Forbidden`.
- An operation that answers once does not report a failure by throwing: an exception LaunchPad doesn't know is an unexpected error, 500 over
  HTTP. Validation throws for a request with errors whose response has no case for them (see [below](#launchpad-owns-validation)).
- The OpenAPI document and the `.proto` describe each error case, so generated clients see them.

A **stream** still reports a failure by throwing, because it has no response to answer with
([ADR-0014](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0014-a-stream-reports-a-failure-by-throwing.md)). An
`IStreamRequest<T>` handler throws `NotFoundException`, `NotAuthorizedException` or `RequestFailedException`, still in
`Rocket.Surgery.LaunchPad.Foundation`, when its first item is asked for. So does the handler of a request with no response (an `IRequest`).
Over HTTP the exception handler answers it as problem details, so the application calls `app.UseExceptionHandler()`.

Refusals change in two ways:

- **The GraphQL code of `NotAuthorizedException` is `FORBIDDEN`**, the code of the `Forbidden` case. It was `NOTAUTHORIZED`, so change a
  client that looks for that code in `extensions.code`.
- `NotAuthenticatedException` is new, for a caller who isn't signed in: 401 over HTTP, `Unauthenticated` over gRPC and `UNAUTHENTICATED` over
  GraphQL. In 1.x `NotAuthorizedException` was the only exception for both, and answered 403.

Both now also name the case a union response has for them, `Unauthorized` or `Forbidden`, as `case` in the problem details, the gRPC
trailers and the GraphQL extensions.

The gRPC trailers of these exceptions change too. Their details were one text trailer for each of `title`, `link`, `instance`, `message` and the
exception's properties. Now they are one binary trailer, `problem-details-bin`, with all of them as JSON, where `link` is `type` and `message` is
`detail`. A client that reads the old trailers has to read that one. LaunchPad's gRPC interceptors now work on the server only, so a client that
calls another service gets that service's `RpcException` as it is.

A **GraphQL error** has a message and a code from LaunchPad only for LaunchPad's own exceptions and those that implement
`IProblemDetailsData`, which have the code `UNKNOWN`. Any other exception a field throws is HotChocolate's to describe: the error says
`Unexpected Execution Error` and has no code, and `IncludeExceptionDetails` adds the exception's message and stack trace. To tell a client more, answer an error case or throw one of
LaunchPad's exceptions.

## Operations are exposed through operation hosts

1.x mapped mediator requests to MVC actions through `RestfulApiController` and partial action methods. In 2.0 an operation is reachable
over a transport only where an **operation host** lists it, and the generator writes the endpoint, action, gRPC method or GraphQL field
([ADR-0003](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0003-explicit-operation-hosts.md)):

```csharp
// 1.x
[Route("[controller]")]
public partial class RocketController : RestfulApiController
{
    [HttpGet("{id:guid}")]
    public partial Task<ActionResult<RocketModel>> GetRocket(GetRocket.Request request);
}

// 2.0
[OperationHost(Version = "1.0")]
[Operation<GetRocket.Request>(Summary = "Load details of a specific rocket")]
public partial class RocketController;
```

The same host shape serves Minimal APIs, MVC controllers, gRPC services and GraphQL mutations, so an application that exposed its
operations over gRPC or GraphQL by hand can let the generator write those too. See [API generators](../api-generators/) and
[Operations and operation hosts](../../concepts/operations/).

A setting of `[Operation<T>]` or `[OperationHost]` that the transport of the host has no place for is
[LPAD1021](../../diagnostics/operations/#lpad1021), a warning, such as `Route` on a gRPC or GraphQL host. `Name` on a code-first gRPC host is
one of them, as its methods are named after the requests. Remove the setting.

On ASP.NET Core:

- LaunchPad no longer configures Swashbuckle. The OpenAPI documents come from Microsoft.AspNetCore.OpenApi (`AddOpenApi()` and
  `MapOpenApi()`), and `Rocket.Surgery.LaunchPad.Scalar`, which the SDK adds, serves them with the Scalar viewer at `/scalar`.
- OpenAPI is a package of its own, `Rocket.Surgery.LaunchPad.OpenApi`
  ([ADR-0025](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0025-openapi-is-a-package-of-its-own.md)). The SDK adds it, and
  `LaunchPadEnableOpenApi` set to `false` leaves it out. An application that references `Rocket.Surgery.LaunchPad.AspNetCore` without the SDK
  no longer gets OpenAPI with it: add the package, or `AddOpenApi()` doesn't compile. Add it to each library that declares HTTP hosts too, or
  the documents don't describe its operations, as LPAD1061 warns. Its documents state the rules of the application's validators without
  `Rocket.Surgery.LaunchPad.Validation.AspNetCore` too.
- Problem details come from ASP.NET Core's own `IProblemDetailsService`, not Hellang.Middleware.ProblemDetails: replace
  `app.UseProblemDetails()` with `app.UseExceptionHandler()`.
- A controller with `[ApiController]` answers 400 for what MVC can't read, and for an invalid model of an action you wrote, as in any
  ASP.NET Core application. For a generated action [LaunchPad's validation](#launchpad-owns-validation) checks the rules, so a request that breaks one is a 422. To have
  your own actions run with an invalid model, set `ApiBehaviorOptions.SuppressModelStateInvalidFilter`: a generated action still answers 400 for
  what can't be read.
- Health checks are mapped with `app.MapLaunchPadHealthChecks()`. See [Health checks](../health-checks/).

## API versions are in the URL

A versioned operation of a generated HTTP server is mapped under its version: `{RoutePrefix}/v{version}/{group}`
([ADR-0017](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0017-versions-are-in-the-url.md)). An operation that
answered `GET /api/rockets/{id}?api-version=2.0` in 1.x answers `GET /api/v2/rockets/{id}` in 2.0, and the old URL answers 404.

- Every versioned route of the application moves, which breaks its callers. A client generated from the OpenAPI document picks up the new
  paths when it is generated again.
- A minor version of 0 is left out of the segment: `1.0` is `v1`, `2.1` is `v2.1`.
- A host with no version, and an operation with no version on it, keep their routes.
- A `Location` written for `[Creates]` carries the version of the operation it points at.
- These hosts don't need Asp.Versioning, so an application that has no other use for it can drop the package and its `AddApiVersioning()`.

To keep a host on the query string for now, set `VersionInQueryString` on it:

```csharp
[OperationHost(Version = "1.0", VersionInQueryString = true)]
```

It is mapped with Asp.Versioning as before. See [API versions](../api-generators/#api-versions).

## Each audience has its own OpenAPI document

A generated HTTP operation is described by the OpenAPI document of its audience and version, `internal-v1` for an operation with no
audience on a host of version `1.0`, and no longer by the default `v1` document
([ADR-0018](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0018-an-operation-declares-its-audience.md)). The `v1`
document now lists only the hand-written endpoints.

- A client generated from `/openapi/v1.json` is generated from the document of its audience instead: `/openapi/internal-v1.json`, or with
  Chirograph `DocumentName="internal-v1"` on its `OpenApiClient`.
- In `v1`, a hand-written endpoint's parameters have the names the server binds (`user_id`, not `userId`), two controller actions of one name
  have an operation ID each, and `text/plain` and the patch media types stay where they are all an endpoint has. A client generated from the
  document may get other names for those. See [hand-written endpoints](../api-generators/#hand-written-endpoints).
- A viewer the application set up by hand, such as Swagger UI pointed at `/openapi/v1.json`, no longer shows the generated operations.
  Point it at the document of each audience and version, or reference `Rocket.Surgery.LaunchPad.Scalar`, whose viewer lists every document.
- Set `Audience = ApiAudience.Public` or `ApiAudience.Private` on an `[Operation<T>]` to move it to that audience's document. See
  [audiences](../api-generators/#audiences).

## A precondition failure is Aborted over gRPC

An error case marked `[ApiError(412)]` with no gRPC status of its own, `PreconditionFailed` among them, answers `Aborted` where it
answered `FailedPrecondition` in 1.x
([ADR-0015](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0015-entity-tags-are-explicit-members.md)). `Aborted`
tells a gRPC caller to retry from a fresh read, which is what a stale entity tag needs. `Conflict` still answers `FailedPrecondition`.

- A gRPC client that checks for `FailedPrecondition` after a write with an entity tag checks for `Aborted` instead.
- To keep the old status for a case, give it one: `[ApiError(412, GrpcStatus = 9)]`, 9 being `FailedPrecondition`.

Entity tags themselves are explicit: a response's `[ETag]` member is sent as the `ETag` header, a request's `[IfMatch]` member is read
from `If-Match`, and the handler answers `PreconditionFailed` for a stale one. A caller may list several entity tags in `If-Match`: declare the member as a
list to accept them, as a single value answers 400 for a list. See
[Optimistic concurrency](../api-generators/#optimistic-concurrency).

## List operations answer pages

A list operation can answer one page at a time: its response is Foundation's `CursorPage<T>` or `OffsetPage<T>`, and its request
implements `ICursorPageRequest` (`After`, `Limit`) or `IOffsetPageRequest` (`Page`, `PageSize`). The HTTP servers send an RFC 8288 `Link`
header for the other pages, and gRPC and GraphQL carry the page as it is. `request.Within(defaultPageSize, maxPageSize)` gives the handler
the page to read within your limits. See [Paged responses](../api-generators/#paged-responses).

The samples' `ListRockets` and `ListLaunchRecords` answered a stream in 1.x and answer a page in 2.0. An application whose list operations
are streams can keep them, since a stream still suits a caller that reads every item, but a caller that shows a few items at a time is
better served by a page. Moving an operation from a stream to a page changes what its callers read: a JSON object with `items` instead of
an array or NDJSON.

## LaunchPad owns validation

LaunchPad 1.x validated with FluentValidation, through a MediatR pipeline behavior and an ASP.NET Core filter. 2.0 has validation of its
own, in `Rocket.Surgery.LaunchPad.Foundation`, written at build time by a source generator
([ADR-0013](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0013-launchpad-owns-validation.md)). FluentValidation is no
longer referenced or supported.

- Mark a validated type `[Validate]` and put rule attributes on its members (`[NotEmpty]`, `[MaxLength(30)]`, `[InclusiveBetween(1, 33)]`,
  from `Rocket.Surgery.LaunchPad.Validation.Rules`), or write them as a **function validator**, a static
  `Validate(IValidationBuilder<T> v, ...)` method in a partial type that takes the services its rules need. Its chains read like the
  rules of an `AbstractValidator<T>`: `v.Ensure(x => x.Name).NotEmpty().MaxLength(30);`.
- Inject `IValidator<T>` and await `ValidateAsync`; there is no synchronous validation.
- A request is validated before its handler runs, and one with errors is answered with the `UnprocessableEntity` case of its response
  (422 over HTTP, `InvalidArgument` over gRPC). Streams, notifications and requests with no response throw
  `ValidationFailedException` instead.
- **A client reads the failures in another form.** `errors` in the problem details is an object of the member's path to an array of objects
  with a `code`, a `message` and `arguments`, in every 422 and in the 400 of an `Invalid` case. The `Errors` of both cases is an
  `IReadOnlyDictionary<string, ValidationError[]>`, so a handler that returns one writes `new ValidationError("Taken", "The pad is taken")`
  where it had the message alone.
- **gRPC and GraphQL have one form of failure each.** A gRPC client reads the `validation-failures-bin` trailer, which a union response has
  now too, with `case` beside it; it holds errors only, without a `severity`. A GraphQL client reads one `BAD_USER_INPUT` error with
  `extensions.errors`, the object HTTP has, where a request without a response had a `VALIDATION` error for each failure, with
  `propertyName` and `errorCode`. The constant `ValidationErrorFilter.ValidationCode` is now `ErrorCode`, and its value is `BAD_USER_INPUT`.
  The gRPC status message of an `Invalid` or `UnprocessableEntity` a handler returns has a line for each of its errors after its detail.
- **Warnings are notices everywhere.** The `notices` of a 422 are gone from its body: they are in the `Validation-Notices` header, as for an
  accepted request, and the requests LaunchPad's mediator validates have them there without code of yours.
- **A Blazor form is submitted with warnings.** They were messages of the form, which kept it from being submitted. They are its notices now:
  add `<ValidationNotice For="..." />` beside an input, or a `<ValidationNoticeSummary />`, to
  [show them](../../concepts/validation/#blazor-forms). Failures of nested objects and items are beside their own input, not in the summary only.
- **A list of failures has an end.** An answer has 100 failures at most, and one that was cut ends with an entry of the code `MoreFailures`
  ([limits](../../concepts/validation/#limits)). A pattern that takes too long is a failure of its rule, where it was an unexpected error.
- **A build can fail with LPAD1045.** It is reported for every request with rules whose response has no case for the failures, whether the
  rules are attributes, a `Validate` function, a class validator or those of a class or interface the request derives from. Make the response
  a union with an `UnprocessableEntity` case. Where you turn the error off, a request with errors throws `ValidationFailedException`, which
  each transport answers as a validation failure (over HTTP where the application calls `UseExceptionHandler()`).
- The transports are packages the SDK adds: `Validation.AspNetCore`, `Validation.Grpc`, `Validation.HotChocolate` and `Validation.Blazor`.
- The OpenAPI documents state the rules as they are checked: a member with `[NotNull]` or `[NotEmpty]` is required and never `null`, so a
  generated client may type it otherwise than before.
- `LaunchPadEnableValidation=false` turns it off in a project.

See [Validation](../../concepts/validation/) for the rules, the builder and what the generator writes.

## JSON without reflection

LaunchPad 2.0 reads and writes JSON only with System.Text.Json source generated contexts, never through reflection, under JIT as well as
native AOT ([ADR-0007](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0007-no-json-reflection.md)).

- Newtonsoft.Json is no longer supported: `Foundation.NewtonsoftJson`, `AspNetCore.NewtonsoftJson`, `Spatial.NewtonsoftJson` and
  `Mapping.NewtonsoftJson` are gone. Move to System.Text.Json.
- An executable gets a JSON context written for it from the JSON context manifests of the libraries it references: every Keryx request
  and its response, every patch type and every type marked `[IncludeInJsonContext]`. A type that crosses the wire any other way needs a
  context of your own.
- ASP.NET Core's reflection resolver is taken out of the HTTP JSON options too, so a missing type fails during development.
  `LaunchPadAspNetCoreJsonReflection=true` keeps it while you migrate.
- LPAD1030 names each Minimal API body or response type that no JSON context declares, in the generated endpoints and your own. One in an
  endpoint of your own makes every endpoint of the application answer 500. It names a form mapped to an object too, without which the OpenAPI
  document answers 500. LPAD1055 names those of your own controllers' actions, without
  which the OpenAPI document answers 500.

See [JSON and native AOT](../json-and-native-aot/).

## Logging and telemetry come from the Hosting templates

The `Serilog` and `Telemetry` packages are gone. `Rocket.Surgery.LaunchPad.Hosting`, which every application with a host model gets,
ships their Joints as [templates](../../concepts/templates/#the-hosting-templates): reference a Serilog sink or enricher, or an
OpenTelemetry instrumentation or exporter, and the Joint that turns it on is written into the application.

- Remove the `Serilog` and `Telemetry` package references and reference the sinks, enrichers and instrumentations you use directly. See
  [Logging and telemetry sinks](../choosing-packages/#logging-and-telemetry-sinks).
- An `ISerilogConvention` becomes an `ISerilogJoint` (`Joinery.Dovetail.Serilog`).
- Request logging is `app.UseLaunchPadRequestLogging()`. Its events have no `QueryString` property unless
  `LaunchPad:RequestLogging:IncludeQueryString` is `true`: see [Request logging](../#request-logging).
- `Serilog.Enrichers.Span` adds the baggage of the activity only where `LaunchPadLoggingOptions.IncludeActivityBaggage` is `true`: see
  [the Hosting templates](../../concepts/templates/#the-hosting-templates).

## Health checks and HTTP clients have safer defaults

- The health report has the exceptions of failed checks only in Development and on the health port. Set
  `LaunchPad:HealthChecks:IncludeExceptions` to `true` to have them everywhere. See
  [The health report](../health-checks/#the-health-report).
- A health check path that isn't one stops the application when it starts: an empty one, `/`, or one without a slash in front or with one at the end.
- An `HttpClient` sends a POST, PUT, PATCH or DELETE once, and so a gRPC call. Call `RetryUnsafeMethods()` on a client whose server handles a
  repeated request once. See [HTTP clients](../#http-clients).
- `null` equals an `Assigned<T>` with nothing assigned, from both sides. Comparing one to `null` with `==` threw before.

## Console applications use the console SDK

1.x command line applications ran on Spectre.Console.Cli through `Rocket.Surgery.Conventions.CommandLine`
(`ConfigureCommandLine`, `SetDefaultCommand`). In 2.0 they use the console SDK, `Rocket.Surgery.LaunchPad.Sdk.Console`, which runs the
commands on ConsoleAppFramework and writes the entry point, so the project has no `Program.cs`:

```xml
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk.Console/2.0.1">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
</Project>
```

Rewrite each Spectre command as a ConsoleAppFramework command. See [Console applications](../console-apps/).

## OpenAPI clients come from Chirograph

1.x clients were generated with NSwag through `OpenApiProjectReference`. Every LaunchPad SDK in 2.0 chains
[Chirograph](https://rocketsurgeonsguild.github.io/Chirograph/), which generates a Kiota or Refitter client at build from each
`OpenApiClient` item, with a Joint that registers it:

```xml
<ItemGroup>
  <OpenApiClient Include="../Rockets.Api/Rockets.Api.csproj" DocumentName="internal-v1" Generator="Refitter" ClientName="RocketsClient" />
</ItemGroup>
```

`DocumentName` names the [document of an audience and version](#each-audience-has-its-own-openapi-document). gRPC clients come from the
`.proto` a host's `GetProto()` exports, and GraphQL clients from the SDL, as before. See
[HTTP clients from OpenAPI](../../concepts/launchpad-sdk/#http-clients-from-openapi) and
[Generating clients](../api-generators/#generating-clients).

## NodaTime is a package of its own

In 1.x `Foundation` depended on NodaTime. In 2.0 NodaTime support is `Rocket.Surgery.LaunchPad.NodaTime` (the clock, `IDateTimeZoneProvider`,
JSON converters and Serilog destructuring), with `NodaTime.HotChocolate` and `NodaTime.StrawberryShake` for GraphQL. The SDK adds them to a
project that references NodaTime; a project that doesn't is free of it. See
[NodaTime with HotChocolate and StrawberryShake](../../concepts/integration-packages/#nodatime-with-hotchocolate-and-strawberryshake).

## Domain primitives

`Rocket.Surgery.LaunchPad.Primitives` is LaunchPad's optional domain primitives package, a port of
[dotnet-domain-primitives](https://github.com/ericksonlopezf/dotnet-domain-primitives)
([ADR-0008](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0008-primitives-is-an-independent-strong-types-package.md),
[ADR-0011](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0011-primitives-is-a-port-of-dotnet-domain-primitives.md)).
An application declares its own domain primitives with one attribute that says what kind each is, and the generator writes the
validation, parsing, JSON, OpenAPI, GraphQL and EF Core support. It depends on no other LaunchPad package, and the SDK never adds it.

The package of the same ID published as `2.0.1-beta` held something else; see the [package map](#package-map). See
[Domain primitives](../../concepts/domain-primitives/).

## InheritFrom copies what `With` can set

`[InheritFrom]` still copies the members of one type onto another and writes a `With` method. Some things differ:

- `With` sets only what the other type has and yours can set. Computed, static and constant members are left out, and a class keeps
  all of its own members, those of its base classes included. An abstract class, or one without a constructor that can be called
  without arguments, has no `With`.
- `With` also sets a member your type declares itself, where the other type has one with the same name and a type that fits. One that can't be
  null doesn't get a value that can.
- A copied property has `new` where it hides one of your base class, and in a sealed type what is `protected` becomes `private`.
- Nested enums and delegates are not copied, like the other nested types. The copied members name the enum of the type they come from. Only
  one that your type can't name, such as a private enum, is still copied.
- `Exclude` and `[ExcludeFromGeneration]` leave out methods, fields and events too, where both types are in one project. They left out
  properties only.
- A type that has nothing to copy, such as an enum or `typeof(Page<>)`, is an error (LPAD0009).

## A GraphQL input gives a value that is sent as null its default

The members of an `IOptionalTracking<T>` input are nullable, so a client can send null for one that can't be null. An enum then ended in a
`NullReferenceException` in `ApplyChanges`, or was ignored where the tracking type is a struct. It gets its default now, as a number always
did.

## The server fills `[ApiIgnore]` and `[ApiService]` members

A member marked `[ApiIgnore]` always has its default in the handler, and one marked `[ApiService]` is always the application's service, on
every transport. [Members the server fills](../api-generators/#members-the-server-fills) has the rules. What to look at in your requests:

- A member that carries something from the caller, or that an input's `Create()` sets, can't have either attribute. Remove it there.
- A member with one of them is public (LPAD1063), and has a `set` accessor, or an `init` accessor on a record. It is LPAD1006 otherwise, over
  gRPC and GraphQL too. A member that is computed (`=> ...`) needs neither the accessor nor the attribute.
- An `[ApiIgnore]` member isn't `required`, unless the constructor that sets it is marked `[SetsRequiredMembers]` (LPAD1064).
- An `[ApiIgnore]` collection with a getter only gets an accessor too (LPAD1006). `[JsonIgnore]` is enough for one that is computed.
- A member with one of them that has a getter with code of its own has no accessor that isn't public, and no constructor that isn't public has a
  parameter of its name (LPAD1065).
- A member of a type inside the request can't have them (LPAD1062). Move it to the request.

## Types that are gone

Nothing in 2.0 uses these.

| 1.x type                                                                 | Instead                                                                                                                             |
| ------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------- |
| `LpContext<TContext>`                                                    | Derive from `DbContext`, with the two settings below.                                                                               |
| `WithMvc()`, `WithMvcCore()`                                             | `AddMvc()` or `AddControllers()` of ASP.NET Core. `Rocket.Surgery.LaunchPad.AspNetCore.Mvc` adds MVC to an application by itself.   |
| `FoundationOptions`                                                      | See the settings below.                                                                                                             |
| `RocketChocolateOptions`                                                 | Its one setting added the query `version`, with what the application's assembly says of itself. Write it as a query of your own.    |
| `[GenerationIgnore]`                                                     | `[ExcludeFromGeneration]`, which means the same.                                                                                    |
| `IntToStructBaseType`, `StringToStructBaseType`, `StringToClassBaseType` | Hot Chocolate's `ScalarType<TRuntimeType, TLiteral>`, or a [domain primitive](#domain-primitives), which gets its scalar by itself. |
| `VoidType`                                                               | A mutation that answers with nothing returns `true`. A scalar of your own derives from Hot Chocolate's `ScalarType`.                |

The settings of `FoundationOptions`:

- `DateTimeZoneSource` is a setting of `NodaTimeOptions` in `Rocket.Surgery.LaunchPad.NodaTime`. Set it there, or the application goes on with
  the time zones NodaTime ships.
- `RegisterValidationOptionsAsHealthChecks` has no replacement: invalid options are not reported as a health check. A type with
  [LaunchPad's validation](#launchpad-owns-validation) is an `IValidateOptions<T>` too, so `ValidateOnStart()` stops an application with invalid options.
- `ValidatorLifetime` and `MediatorLifetime` have no replacement. The validation generator picks the lifetime of each validator, and Keryx that
  of its handlers.
- `EntryAssembly` has no replacement, as nothing scans for assemblies when the application runs.

`LpContext` applied the entity configurations of the context's assembly, and stored dates as numbers on SQLite, which can't compare or sort a
`DateTimeOffset`. A context that says so itself reads the same database, where the dates are
properties of the entities. `LpContext` left shadow properties and those of complex types as they were, and replaced a conversion an entity
configuration sets. If you have any of them, compare the next migration before you apply it:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(RocketDbContext).Assembly);
    base.OnModelCreating(modelBuilder);
}

protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    base.ConfigureConventions(configurationBuilder);
    if (!Database.IsSqlite()) return;
    configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    configurationBuilder.Properties<DateTime>().HaveConversion<DateTimeToBinaryConverter>();
}
```

The public classes and records that stay are sealed, unless their documentation says what is derived from them. An exception of your own derives
from `ProblemDetailsException`.

## AutoMapper and Azure Functions are gone

- **AutoMapper.** The `Mapping` packages, which held AutoMapper profiles and converters, are gone, and nothing in LaunchPad uses
  AutoMapper. The samples map with [Mapperly](https://github.com/riok/mapperly), a source generator that works under native AOT; any
  mapper, or a hand-written `ToModel()`, works.
- **Azure Functions.** The `Functions` package is gone, and LaunchPad has no host model of its own for Azure Functions. What LaunchPad has for
  them is a timer that [sends the outbox of event hosts](../../concepts/events/#sending-from-azure-functions), and triggers with which event
  hosts [receive from Azure Service Bus](../../concepts/events/#receiving-in-azure-functions).

## Testing

`Rocket.Surgery.LaunchPad.Testing` and `Rocket.Surgery.LaunchPad.AspNetCore.Testing` are gone, and LaunchPad ships no test package.

- Test a Joint through Dovetail's generated exports. See [Testing a Joint](../writing-a-joint/#testing-a-joint).
- Replace the fake clock convention with `Microsoft.Extensions.TimeProvider.Testing`'s `FakeTimeProvider`, or NodaTime.Testing's
  `FakeClock`, registered by the test.
- Replace `LaunchPadWebAppFixture` (Alba) with ASP.NET Core's `WebApplicationFactory<TEntryPoint>`, or with Alba directly.
- LaunchPad's own tests run on [TUnit](https://tunit.dev) with Microsoft.Testing.Platform, with `Rocket.Surgery.Extensions.Testing.TUnit`
  for test logging; any test framework works for an application.
