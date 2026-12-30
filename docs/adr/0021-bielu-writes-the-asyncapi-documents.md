# Bielu writes the AsyncAPI documents, from a description of LaunchPad's own

The AsyncAPI documents are written by [Bielu.AspNetCore.AsyncApi](https://apidescriptions.bielu.pl/index.html). LaunchPad's generator writes a description of each application's events in a model of LaunchPad's own, and one package turns it into Bielu's document through a document transformer, the only seam of Bielu's that could express everything a Service Bus event needs. Bielu supplies what LaunchPad would otherwise build: schemas from the application's JSON options, the endpoint, the named documents and the files written at build time. Keeping Bielu's types out of the generated code lets LaunchPad replace it without changing applications.

- **Documents.** One for each audience and version, as for operations ([ADR-0018](0018-an-operation-declares-its-audience.md)), served beside the OpenAPI documents and added to Scalar by the AsyncAPI package.
- **Order of registration.** Bielu replaces OpenAPI's document provider to write files at build time, which makes every OpenAPI document answer 500 under native AOT when OpenAPI is registered first, as LaunchPad does. So the AsyncAPI package puts back every service Bielu removes or replaces, and writes a module initializer into the application as a template, which loads Bielu's build-time provider before OpenAPI's. That provider finds the OpenAPI documents by itself, so the order the two are registered in doesn't matter. In an application without an event host, the package registers that provider with no documents of its own, or the build would fail. Both kinds of file are written at build time, and every endpoint works under native AOT, inside a LaunchPad application (`foundation/test/Api/Aot/Api.Aot.Application`).
- **Native AOT.** The trimming and AOT warnings of Bielu and of the AsyncAPI object model below it are listed as known origins in the AOT tests.

- **Worker services.** Their build writes their documents with the same tool as a web application's. A worker is ended once its host is built, so nothing of it starts. OpenAPI is taken out of an application without routing, as it has no endpoints to describe.

## Considered options

- **LaunchPad writes the document itself.** It ran once on a small record with no warnings and no conflict. Rejected: LaunchPad would own shared schemas, unions, validation rules, the endpoint and the files written at build time.
- **Generated code that uses Bielu's types directly.** Rejected: each major version of Bielu, three since August 2026, could then break applications.
- **Register AsyncAPI before OpenAPI, with the same initializer.** Planned first. Rejected when it was built: it works, but an application or a joint that calls `AddOpenApi()` earlier would bring the 500 back.
- **Register AsyncAPI first and nothing else.** Rejected: no AsyncAPI files are written at build time, which pipelines need, and a worker service could publish its document only through a command-line switch of its own.

## Consequences

- LaunchPad depends on a project mostly written by one author, and on a smaller object model below it. The model of LaunchPad's own is what makes that dependency replaceable.
- Nothing is reported upstream, by choice, so the workaround stays as long as Bielu replaces OpenAPI's document provider.
- The initializer relies on the undocumented order of `AppDomain.GetAssemblies()`, and the build's `--openapi-version` is not passed on to the OpenAPI documents. Microsoft's build targets write no files, of either kind, for a project with `TargetFrameworks` that is built with `-f`.
