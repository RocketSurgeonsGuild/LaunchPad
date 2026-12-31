# An operation declares its audience

Each operation on an HTTP operation host says who it is for: `Private` (the application's own front end, which changes with it), `Internal` (other teams of the same organization) or `Public` (partners and customers). `Internal` is the default. The audience decides which OpenAPI document describes the operation. There is one document for each audience and version that has operations, named like `public-v2`, and unversioned operations are in the audience's plain document (`internal`).

The audience is set on the operation, on `[Operation<T>]`, so one host can hold a public read and an internal write of the same resource. LaunchPad checks nothing about it. A public operation without a version builds without a warning. An audience set on a gRPC or GraphQL host does nothing, and LPAD1021 says so, as of every setting a transport has no place for.

An event declares its audience the same way, on the event host that lists it, with the same three audiences and the same default, and its AsyncAPI document is named the same way ([ADR-0019](0019-events-are-declared-on-event-hosts.md)). An event for partners is as hard to change as an operation for partners.

Every document is served in every environment, and so is the viewer. `Rocket.Surgery.LaunchPad.Scalar` is a new integration package that maps Scalar and lists the documents, and the LaunchPad SDK adds it to a web host that has OpenAPI. `LaunchPadEnableScalar=false` leaves it out. OpenAPI itself can be left out as well ([ADR-0025](0025-openapi-is-a-package-of-its-own.md)).

## Considered options

- **Audience on the operation host.** One line for a whole host. Rejected: it forces a host per audience, and hosts are divided by resource.
- **Free-form audience names.** Rejected: the three audiences say how freely an operation may change, and a name an application invents says only which document it is in.
- **Warn about a public operation with no version.** Rejected: whether a public API is versioned from its first day is the application's decision.
- **Serve only the public document outside Development.** Rejected: an API's description is no secret, its authorization is what protects it, and a front end team needs the private document of the deployed application.

## Consequences

- A production deployment publishes the description of its private and internal operations to anyone who can reach it. An application that does not want that sets `LaunchPadEnableScalar=false` and maps the documents it chooses.
- An audience is documentation. It authorizes nothing, and a private operation is exactly as reachable as a public one.
- A client generated from one document sees only that audience's operations, so a front end that calls private and public operations reads two documents.
