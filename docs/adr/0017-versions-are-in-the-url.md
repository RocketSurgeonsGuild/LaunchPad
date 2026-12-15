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

## Version and deprecation headers

Decided in [#3446](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3446). A route whose version is in the path is mapped by routing alone, so Asp.Versioning neither selects nor reports it. The generated server sends its headers instead.

- On such a route the generated endpoint writes `api-supported-versions`, `api-deprecated-versions`, `Deprecation`, `Sunset` and their `Link` headers itself, from the application's `IPolicyManager<SunsetPolicy>`, `IPolicyManager<DeprecationPolicy>` and `IReportApiVersions`. Asp.Versioning never selects or rejects a request on these routes.
- A host with `VersionInQueryString` keeps Asp.Versioning's metadata and selection as they are.
- A policy is looked up by the API group's name and the version, then by the version alone, with Asp.Versioning's own step between them, the name alone. `api-supported-versions` lists every version the generator knows for that group.
- The headers are written before the handler runs, so every response of the operation carries them, error cases and streams included.
- The code is generated inline in each endpoint, for Minimal API and controllers alike, and only when the server references `Asp.Versioning.Http`.

One operation can also carry dates of its own:

- Foundation's `[Deprecated("2027-01-01", Sunset = "2027-07-01", Link = "https://...")]` on the request. Dates are days, `yyyy-MM-dd`, read as midnight UTC.
- It requires `[Obsolete]`, which keeps marking the operation deprecated in every contract.
- It sends `Deprecation`, and `Sunset` and `Link` when given, on query string hosts too, where it replaces what Asp.Versioning wrote. An operation's own dates win over its version's policy for that operation.
- In OpenAPI the dates are `x-deprecation-date` and `x-sunset-date` on the operation, and `Link` is its `externalDocs`. gRPC and GraphQL get only what `[Obsolete]` gives them.
- `[Deprecated]` without `[Obsolete]` is an error (LPAD1052), a date that does not parse or a sunset before the deprecation is an error (LPAD1053), and `[Deprecated]` in a server without Asp.Versioning is a warning (LPAD1054), since it has no effect there.

### Considered options

- **Generate Asp.Versioning metadata for routes versioned in the path**, read with a URL segment reader. Rejected: the reader would have to be the URL segment alone, beside any query string hosts, and Asp.Versioning would select and reject requests that routing already settled.
- **Accept the limitation**, so that reporting and sunset headers apply only to query string hosts. Rejected: the default host would tell its callers nothing about versions and their end.
