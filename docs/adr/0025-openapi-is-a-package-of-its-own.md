# OpenAPI is a package of its own

Everything LaunchPad does for OpenAPI documents is in `Rocket.Surgery.LaunchPad.OpenApi`: the schema and operation transformers, `OpenApiJoint`, and the transformer that states validation rules in the schemas. Until 2.0 the first two were in `Rocket.Surgery.LaunchPad.AspNetCore` and the last in `Rocket.Surgery.LaunchPad.Validation.AspNetCore`, so each of them brought `Microsoft.AspNetCore.OpenApi` into every ASP.NET Core application, and an application could not leave it out.

An application that describes its API in another way, or not at all, now carries no OpenAPI services and no document that answers 500 for a type nobody meant to describe. It keeps problem details, health checks, uploads and file results, and the 422 of a rejected request.

- **Most applications notice nothing.** The LaunchPad SDK adds the package to every ASP.NET Core application. `LaunchPadEnableOpenApi=false` leaves it out, and `Rocket.Surgery.LaunchPad.Scalar`, which serves its documents, with it.
- **A library that declares hosts needs it too.** The generators describe an operation only where the project of its host references OpenAPI. Without the package no document would describe a library's operations, and nothing would say so. So the SDK adds it to every other project that references `Rocket.Surgery.LaunchPad.AspNetCore` or `Rocket.Surgery.LaunchPad.AspNetCore.Mvc` itself, a library with hosts among them. A library that gets those through another package, or has no SDK, has to reference it, and LPAD1061 warns where it doesn't.
- **One package, with the validation rules.** They need nothing an application with OpenAPI doesn't have: the manifests are Foundation's. An application without `Rocket.Surgery.LaunchPad.Validation.AspNetCore` gets the rules of its validators in the documents as well, and those of a referenced library's. The schemas of its problem details require `type` and `title`, which are always there.
- **What an application without documents needs stays in `Rocket.Surgery.LaunchPad.AspNetCore`.** `ApiDocument`, with which another package lists a document of its own in the viewer, and the JSON metadata of uploads, streams and file results, which ASP.NET Core asks for when it answers with a file.
- **A worker service has no OpenAPI.** It can get the package through a library that declares hosts. `OpenApiWithoutEndpointsJoint` takes the services out again where there is no routing, or the worker would not start in development. It is in `Rocket.Surgery.LaunchPad.AspNetCore`, as the library may have `Microsoft.AspNetCore.OpenApi` without this package.

## Considered options

- **A switch in `Rocket.Surgery.LaunchPad.AspNetCore` that registers nothing.** The packages would still be restored and published, and the generators would still describe every operation, as they look at the references.
- **A second package for the validation rules.** It would hold one transformer and one joint, and an application would have to know about it to get complete documents.

## Consequences

`PackageArchitectureTests` fails when a package below it brings `Microsoft.AspNetCore.OpenApi` again.

An application that references `Rocket.Surgery.LaunchPad.AspNetCore` without the SDK and wants OpenAPI has to add the package. The namespaces changed with the package, from `Rocket.Surgery.LaunchPad.AspNetCore.Joints` to `Rocket.Surgery.LaunchPad.OpenApi.Joints`, which only code that names a joint notices.
