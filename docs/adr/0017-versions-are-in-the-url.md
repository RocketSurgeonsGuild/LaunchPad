# An API version is part of the URL

An operation host that declares a version is mapped under it: `{prefix}/v{version}/{group}`, so `api/v2/rockets`, or `api/v2.1/rockets` for a minor version. The `api-version` query string is no longer read for such a host. A host can opt back to the query string with a setting on `[OperationHost]`. A host with no version has no version segment.

LaunchPad used Asp.Versioning's default, the query string. With the version in the path a URL says which API it belongs to wherever it turns up: in a log line, a cache key, a gateway rule or a link pasted into a ticket. A proxy can also route `/v1/` and `/v2/` to different deployments without reading the query.

## Considered options

- **Keep the query string as the default** and make the URL segment opt-in. Rejected: most public HTTP APIs put the version in the path, and a default most applications change is a poor default.
- **Accept both on the same route.** Rejected: two ways to ask for a version give two cache keys for one resource, and a request that names both differently has no right answer.
- **A header or a media type parameter.** Rejected: a request can no longer be pasted into a browser or a ticket, and logs and caches miss the version unless they are configured for it.

## Consequences

- Every versioned route of an existing application moves. It is a breaking change for that application's callers, made before 2.0 for that reason.
- A `Location` the servers write (`[Creates]`, `[Starts<T>]`) carries the version of the operation it points at.
- The OpenAPI documents are divided by version, and by audience ([ADR-0018](0018-an-operation-declares-its-audience.md)).
- gRPC and GraphQL are not affected. A gRPC service is versioned by its package.
