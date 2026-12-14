---
title: Migrating to 2.0
description: What changes for an application that moves from LaunchPad 1.x to 2.0.
---

LaunchPad 2.0 changes some behaviour an application's callers can see. Each section says what changed and what to do about it.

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
