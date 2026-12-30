# AsyncAPI: research

Status: **research, 2026-12-20**. It decides nothing; the [open decisions](#11-open-decisions) are at the end. LaunchPad was read at commit `ea7dcd9e00`, with ASP.NET Core 11.0.1, Scalar.AspNetCore 3.6.0, Keryx 0.2.2 and Bielu.AspNetCore.AsyncApi 3.6.2 (commit `80d79b83`).

The question: can LaunchPad generate an AsyncAPI document the way it generates its OpenAPI documents, and is [Bielu.AspNetCore.AsyncApi](https://apidescriptions.bielu.pl/index.html) the library to do it with?

How far to trust this:

- The findings a design would rest on were checked a second time against their sources, and the main experiments were run again. What that check corrected is corrected here.
- _(Single source)_ marks a statement that was read or run once and not checked again.
- "Run" means a throwaway application, not kept in the repository. Native AOT was run on macOS arm64 only. Of LaunchPad itself, only its validation and idempotency behaviors were run, from a copy of that commit ([section 9](#9-carrying-events-over-azure-service-bus)).

Contents:

1. [What matters most](#1-what-matters-most)
2. [What LaunchPad has today](#2-what-launchpad-has-today)
3. [What AsyncAPI can and cannot say](#3-what-asyncapi-can-and-cannot-say)
4. [The Bielu library](#4-the-bielu-library)
5. [Native AOT and the OpenAPI conflict](#5-native-aot-and-the-openapi-conflict)
6. [Other ways to write the document](#6-other-ways-to-write-the-document)
7. [The viewer](#7-the-viewer)
8. [Server-sent events, SignalR and brokers](#8-server-sent-events-signalr-and-brokers)
9. [Carrying events over Azure Service Bus](#9-carrying-events-over-azure-service-bus)
10. [Not verified](#10-not-verified)
11. [Open decisions](#11-open-decisions)

---

## 1. What matters most

1. **There is nothing to describe yet.** LaunchPad has no SignalR, server-sent events, WebSocket, subscription or broker code. Its streams are already in the OpenAPI documents and the exported `.proto`. An AsyncAPI document needs a new way to declare and send an event first ([section 2](#2-what-launchpad-has-today)).
2. **No library infers it.** ASP.NET Core builds OpenAPI documents from the endpoints. No equivalent exists for AsyncAPI: Bielu does not read mapped hubs or server-sent events endpoints. LaunchPad's generator has to supply every channel, operation and message ([section 4](#4-the-bielu-library)).
3. **Bielu has a seam that fits.** Generated code can hand it each document's contents, by document name, with no attributes on the application's types and no reflection over assemblies. `internal` and `public-v2` work as AsyncAPI document names ([section 4](#4-the-bielu-library)). For Service Bus only one of its two seams, the document transformer, can express everything ([section 9](#what-the-document-can-say)).
4. **Bielu breaks the OpenAPI documents under native AOT.** If `AddAsyncApi` runs after `AddOpenApi`, every OpenAPI document answers 500. Registering AsyncAPI first, plus an OpenAPI registration made only while the build writes its files, gives both, except in a project that sets `PublishAot`, whose build then fails. Two additions in the application made every order work ([section 5](#registering-asyncapi-first)).
5. **Bielu fails LaunchPad's native AOT check.** It works, but the publish warns, and LaunchPad's check rejects unlisted warnings ([section 5](#5-native-aot-and-the-openapi-conflict)).
6. **Bielu is young and mostly one person's work**, with three major versions between August and November 2026 ([section 4](#4-the-bielu-library)).
7. **Scalar needs no plugin.** The version LaunchPad pins shows AsyncAPI and OpenAPI documents on one page ([section 7](#7-the-viewer)).
8. **Server-sent events are described better by OpenAPI.** ASP.NET Core 11 already writes them with their item type. AsyncAPI has no standard way to say server-sent events, SignalR or gRPC ([section 3](#3-what-asyncapi-can-and-cannot-say)).
9. **Typed SignalR hubs (`Hub<T>`) do not work under native AOT**, and they are the only place SignalR lists what a server sends ([section 8](#8-server-sent-events-signalr-and-brokers)).
10. **A received event needs a Keryx request of its own**, beside its handler in the receiving service. LaunchPad can write it before compilation, with an MSBuild task or with a Roslyn output still marked experimental, but the editor then lags behind a new handler or the event's name is read as text. A change to Keryx would make one generic request serve every event ([section 9](#writing-the-request)).
11. **An EF Core outbox under native AOT rests on support Microsoft calls experimental**, whichever library is chosen. Service Bus itself is not the obstacle ([section 9](#the-outbox)).
12. **No library is a clear fit for Service Bus.** Wolverine and Mocha both worked with Keryx as the only mediator, each with defaults that can surprise. Mocha's outbox supports PostgreSQL only. Writing it on the Azure client also worked, and LaunchPad would then own the edge cases ([section 9](#which-library)).
13. **AsyncAPI has no standard fields for Service Bus.** Topics and queues fit as channels, and everything else needs `x-` fields ([section 9](#what-the-document-can-say)).
14. **An inbox and a lease-based outbox of LaunchPad's own worked on PostgreSQL and SQL Server**, mostly as the same LINQ. Each event was handled once for what the handler writes in the inbox's transaction, and sent at least once. Three parts of the outbox had to change on the way ([section 9](#the-inbox)).

## 2. What LaunchPad has today

### How the OpenAPI documents are made

LaunchPad does not write the OpenAPI document. It annotates endpoints, and ASP.NET Core builds the document at run time:

- A generated endpoint carries its document name as its group name ([`MinimalApiGenerator.cs`](../../foundation/src/Analyzers/Hosts/MinimalApi/MinimalApiGenerator.cs#L230), [`ControllerGenerator.cs`](../../foundation/src/Analyzers/Hosts/Controllers/ControllerGenerator.cs#L193)). The name is the audience and, when there is one, the version (`HttpHost.DocumentName` in [`HttpModels.cs`](../../foundation/src/Analyzers/Hosts/Http/HttpModels.cs)).
- [`OpenApiDocumentsGenerator`](../../foundation/src/Analyzers/OpenApi/OpenApiDocumentsGenerator.cs#L21-L45) writes `AddLaunchPadOpenApiDocuments()`, and a [template in Foundation](../../foundation/src/Foundation/build/LaunchPadOpenApiDocumentsJoint.cs.template) supplies the joint that calls it.
- [`OpenApiJoint`](../../openapi/src/OpenApi/Joints/OpenApiJoint.cs) always calls `AddOpenApi()` and puts LaunchPad's transformers on every document.
- [`ScalarJoint`](../../openapi/src/Scalar/Joints/ScalarJoint.cs) maps the documents and the viewer. It finds names [only among `OpenApiOptions` registrations](../../openapi/src/Scalar/OpenApi/OpenApiDocumentNames.cs#L20-L35), so it would not see an AsyncAPI document.
- Files are written at build time by `Microsoft.Extensions.ApiDescription.Server`, which each project opts into ([`Sample.Minimal`](../../sample/Sample.Minimal/Sample.Minimal.csproj)). No LaunchPad package adds it. _(Single source)_

"Like OpenAPI" therefore needs something in the role ASP.NET Core plays: a library that builds the document at run time, or a LaunchPad generator that writes all of it.

### What already crosses the wire

- **Streams.** A Keryx stream request is answered over HTTP as `application/x-ndjson`, one JSON item per line ([generator](../../foundation/src/Analyzers/Hosts/MinimalApi/MinimalApiGenerator.cs#L473-L519)), and over gRPC as server streaming ([`GrpcEmit.cs`](../../foundation/src/Analyzers/Grpc/GrpcEmit.cs#L48)). GraphQL hosts skip it with LPAD1015 ([`GraphQLMutationGenerator.cs`](../../foundation/src/Analyzers/HotChocolate/GraphQLMutationGenerator.cs#L45-L49)).
- **These streams are already documented.** The OpenAPI document lists the NDJSON response as an array of its items ([snapshot](../../sample/test/Sample.Minimal.Tests/snapshots/FoundationTests.OpenApiDocument_name=private-v1.DotNet11_0.verified.txt#L1372-L1385)), which [OpenAPI 3.2 defines](https://github.com/OAI/OpenAPI-Specification/blob/3.2.0/versions/3.2.0.md) for sequential media types. One gap: the error line that can end a stream of unions is not in the 200 schema.
- **GraphQL subscriptions were dropped** in phase 4 of the [API generators plan](api-generators-plan.md). No ADR or design note decides anything about AsyncAPI, events or brokers.

### Notifications are not events

A Keryx notification never leaves the process. [`IPublisher`](https://github.com/RocketSurgeonsGuild/Keryx/blob/88bda754661414620a3a903012551c86ba81bbc2/src/Keryx/IMediator.cs#L44-L71) has one method, which runs the handlers compiled into the host, and no out-of-process publishing is planned in Keryx's docs or issues. LaunchPad only validates notifications.

Three consequences for an event:

- An operation host cannot list a notification: `[Operation<T>]` knows [three request interfaces](../../foundation/src/Shared/KeryxMediator.cs) and reports anything else.
- A notification is not in the [JSON context manifest](../../foundation/src/Analyzers/Json/JsonContextManifestGenerator.cs#L81-L116) unless it says `[IncludeInJsonContext]` or tracks its properties. An event type would have the same problem, and without JSON metadata it can be neither sent nor described under [ADR-0007](../adr/0007-no-json-reflection.md).
- Keryx's manifest lists the types a host [handles](https://github.com/RocketSurgeonsGuild/Keryx/blob/88bda754661414620a3a903012551c86ba81bbc2/src/Keryx/Internal/KeryxHandlerAttribute.cs#L11-L80), not those it publishes. What an application sends must be declared. [ADR-0003](../adr/0003-explicit-operation-hosts.md) already rejects scanning for marked requests.

Separately, the draft [Keryx PR #11](https://github.com/RocketSurgeonsGuild/Keryx/pull/11) removes `IStreamRequest<T>`, which LaunchPad matches by name today. Built against it, LaunchPad's validator behavior does not compile, and nothing about dispatching a received event changes _(single source)_.

### What a new generator can reuse

- **As it is:** finding hosts, names, groups, versions, audiences, summaries, deprecation, union cases and the reader of validation rule attributes ([`HostPipeline.cs`](../../foundation/src/Analyzers/Hosts/Operations/HostPipeline.cs), [`Models.cs`](../../foundation/src/Analyzers/Hosts/Operations/Models.cs), [`SchemaRules.cs`](../../foundation/src/Analyzers/Hosts/Operations/SchemaRules.cs)). This covers requests and streams; the model has no shape for an event.
- **Not reusable:** verbs, routes, statuses, headers and all of [`OpenApiEmit.cs`](../../foundation/src/Analyzers/Hosts/Http/OpenApiEmit.cs), which is written against Microsoft.OpenApi.
- **Rules from a `Validate` function** exist only at run time, in [`ValidationManifest`](../../foundation/src/Foundation/Validation/ValidationManifest.cs). It is plain data that an AsyncAPI schema step could read. _(Single source)_

The house rules split the work in two: generator code in the one analyzer assembly ([ADR-0004](../adr/0004-one-generator-assembly.md)) and run-time code in an integration package ([ADR-0002](../adr/0002-package-per-integration.md)). The Scalar package (commit `b87de63825`, [#3449](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3449)) is the closest example of adding one.

### Vocabulary

AsyncAPI's core words collide with the [glossary](../../GLOSSARY.md). "Channel" and "protocol" are avoided terms for a transport, and "bus" for the mediator. An AsyncAPI "operation" is sending or receiving a message, while LaunchPad's is a mediator request with its response. The glossary now has "event" and "event host", and its "transport" also carries events.

## 3. What AsyncAPI can and cannot say

The current version is [3.1.0](https://github.com/asyncapi/spec/releases/tag/v3.1.0), of 2026-01-31. A valid document needs [only `asyncapi` and `info`](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md).

- **Direction is the described application's.** `send` means the application sends, `receive` means it expects messages ([spec](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md?plain=1#L839)). A server pushing an event is `send`, and a client calling a hub method is `receive`. The spec advises against deriving the other side's document by swapping them.
- **No standard binding for server-sent events, SignalR or gRPC.** [None is in the bindings repository](https://github.com/asyncapi/bindings/tree/6faa002cf71e766e5072b3015fe9fbc2448a525a). The server-sent events proposal was [closed unmerged](https://github.com/asyncapi/bindings/pull/252), and SignalR is an [open request](https://github.com/asyncapi/spec/issues/1214). The official JSON Schema rejects `bindings.signalr` and accepts `bindings.x-signalr`. Anything written for these today is a convention that may change.
- **A reply cannot say it is a stream.** The [reply object](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md?plain=1#L998) has only an address, a channel and messages.
- **No deprecation of an operation or channel.** `deprecated` is [on schemas only](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md?plain=1#L1987). LaunchPad's `[Obsolete]` and `[Deprecated]` dates would need `x-` fields.
- **OpenAPI schemas cannot be copied unchanged.** The default dialect extends JSON Schema draft-07 and `discriminator` is [a string](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md?plain=1#L1985), where OpenAPI has an object. The only OpenAPI schema format it recommends supporting is 3.0.0.
- **No idea of an audience.** One document for each audience and version is LaunchPad's own choice, and the spec allows it.
- **Brokers fit best.** Topics, queues and consumer groups map directly, in most detail [for Kafka](https://github.com/asyncapi/bindings/blob/6faa002cf71e766e5072b3015fe9fbc2448a525a/kafka/README.md) and [for AMQP 0-9-1](https://github.com/asyncapi/bindings/blob/6faa002cf71e766e5072b3015fe9fbc2448a525a/amqp/README.md). There is no Azure Service Bus binding, and the one for AMQP 1.0, which Service Bus speaks, [defines nothing](https://github.com/asyncapi/bindings/blob/6faa002cf71e766e5072b3015fe9fbc2448a525a/amqp1/README.md) ([section 9](#what-the-document-can-say)).

A hub can be written as one `wss` channel with a message for each method, and a document of that shape passes the official schema. The mapping is the researcher's own, so a tool need not recognize it as a hub.

## 4. The Bielu library

Bielu.AspNetCore.AsyncApi is [MIT licensed, targets net10.0 and net11.0](https://api.nuget.org/v3-flatcontainer/bielu.aspnetcore.asyncapi/3.6.2/bielu.aspnetcore.asyncapi.nuspec) and builds on the object model of ByteBard.AsyncAPI.NET 4.0.0 (Apache-2.0). It writes AsyncAPI 3.1.0 by default. `MapAsyncApi()` serves [`/asyncapi/{documentName}.json`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Extensions/AsyncApiEndpointRouteBuilderExtensions.cs#L35-L168), beside LaunchPad's `/openapi/{documentName}.json`.

### How LaunchPad would feed it

By default it [scans assemblies by reflection](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/ReflectionAsyncApiMetadataProvider.cs#L9-L118) for its attributes. There is no fluent API that declares a channel, operation or message: [`AsyncApiOptions`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/AsyncApiOptions.cs) only configures a document. Its SignalR, server-sent events, gRPC and WebRTC packages contain [binding models only](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/tree/v3.6.2/src/Bielu.AspNetCore.AsyncApi.Extensions.Protocols.Sse). When run, an undecorated hub and an undecorated server-sent events endpoint appeared in no AsyncAPI document.

Its own source generator does not help. It reads attributes from source, and [one generator cannot see what another writes](../adr/0007-no-json-reflection.md), so it would miss anything LaunchPad generates.

Two routes work from generated code. Each gave the same output under JIT, with JSON reflection off and under native AOT. They are not equal in what they can say ([section 9](#what-the-document-can-say)):

| Route                                                                                                                                                                                                   | What LaunchPad writes                                        | Cost                                                                                                                |
| ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------- |
| A keyed [`IAsyncApiMetadataProvider`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/IAsyncApiMetadataProvider.cs) for each document name | Records that describe channels, operations and messages      | Limited to what the library's attributes can say: no `x-` fields on objects, constant header values or channel keys |
| A [document transformer](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Transformers/AsyncApiDocumentTransformerContext.cs) over an empty provider | The channels, operations and messages of the document itself | Generated code is tied to ByteBard's types                                                                          |

The library registers its default provider [with `TryAdd`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Extensions/AsyncApiServiceCollectionExtensions.cs#L119), so one registered earlier wins. A provider should also return a non-null `GetPayloadMessageAttributes()`, or the library [reflects on the payload type](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/AsyncApiDocumentService.cs#L456-L458).

### Schemas

- They come from System.Text.Json's schema exporter over [the application's HTTP JSON options](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/Schemas/AsyncApiJsonSchemaService.cs#L66-L103). With JSON reflection off and a JSON context, the output equalled the JIT output. This fits ADR-0007. It was not run with LaunchPad's `SystemJsonTextJoint`.
- They cannot be shared with the OpenAPI documents. [Microsoft's schema service](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/OpenApi/src/Services/Schemas/OpenApiSchemaService.cs#L30) and Bielu's are both internal, with different object models. LaunchPad's schema transformers would need AsyncAPI versions.
- A C# union is [one message with an `anyOf`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/docs/articles/union-types.md) that holds each case inline. If each case should be a message of its own, LaunchPad has to list them.

### Output to watch

_(Single source, except the last.)_

- `WithDefaultContentType` [has no effect](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/AsyncApiOptions.cs#L365-L380) in 3.6.2, although the docs show it working.
- With no server configured, the served document [invents one from the request](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Services/AsyncApiDocumentService.cs#L1173-L1197) and the build-time document has none, so the two differ.
- Channel keys [drop characters such as `/`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Helpers/AsyncApiNamingHelper.cs). Two addresses that end up equal throw, as do duplicate operation ids.
- The library's optional SignalR console [serializes by reflection](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi.Scalar/ScalarPluginScalarOptionsExtensions.cs#L68) when it is given a list of documents. It worked without one.
- ByteBard rewrites any string that looks like a date, and the result can depend on the build machine's time zone ([section 9](#what-the-document-can-say)).

### Health

- **Releases:** [1.0.0 on 2026-08-02, 2.0.0 on 2026-10-25, 3.0.0 on 2026-11-18, 3.6.2 on 2026-12-18](https://api.nuget.org/v3/registration5-gz-semver2/bielu.aspnetcore.asyncapi/index.json). [2.0 broke a lot](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/docs/articles/migration-to-2.0.md), including renaming its publish and subscribe attributes to receive and send, in that order. [3.0 changed little](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/docs/articles/migration-to-3.0.md) in the AsyncAPI core.
- **People:** one author wrote 1,007 of the 1,041 commits from 2026-06-20 to 3.6.2. The [repository](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions) has 9 stars.
- **The layer below** is [another small project](https://github.com/ByteBardOrg/AsyncAPI.NET), and the same author is its second contributor. Its types are in Bielu's public API, so its major versions break Bielu's consumers too.
- **Tests** are good for its size: CI has a 91% coverage floor and publishes a sample with native AOT. _(Single source)_

## 5. Native AOT and the OpenAPI conflict

Generating AsyncAPI documents works under native AOT with JSON reflection off, given a provider that does not use reflection. It also needs the [runtime directives](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/build/Bielu.AspNetCore.AsyncApi.targets) the package brings through `buildTransitive`: without them every AsyncAPI document answered 500. A LaunchPad package must let those assets flow.

### The conflict

To write files at build time, Bielu [replaces OpenAPI's `IDocumentProvider`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.ApiDescriptions/BuildTimeDocumentServiceCollectionExtensions.cs#L48-L66) with a [`DispatchProxy`](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.ApiDescriptions/OpenApiDocumentProviderProxy.cs#L26-L37), which needs dynamic code. It assumes only the build uses that service, but [`MapOpenApi` resolves it on requests](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/OpenApi/src/Extensions/OpenApiEndpointRouteBuilderExtensions.cs#L33).

| Registration                                                         | AsyncAPI files at build time | OpenAPI under native AOT |
| -------------------------------------------------------------------- | ---------------------------- | ------------------------ |
| `AddOpenApi`, then `AddAsyncApi`                                     | Written                      | 500 for every document   |
| `AddAsyncApi`, then `AddOpenApi`                                     | Missing                      | Works                    |
| `AddOpenApi` both before and after                                   | Written                      | 500 for every document   |
| `AddOpenApi`, then `AddAsyncApi`, then the original service restored | Written                      | Works                    |

- Only whether some `AddOpenApi` ran first matters, because it registers the service [with `TryAdd`](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/OpenApi/src/Extensions/OpenApiServiceCollectionExtensions.cs#L136). Bielu's [build-time guide](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/docs/articles/build-time-generation.md) and its analyzer BASYNC010 are wrong on this point: a later `AddOpenApi` neither hides the files nor repairs the endpoints.
- `OpenApiJoint` always calls `AddOpenApi()`, so a joint that runs after it meets this in every LaunchPad web application published with native AOT.
- The first fix tried kept OpenAPI's registration and put it back when dynamic code is unavailable, finding an internal service by its type name. Only removing the proxy gives 404. [Below](#registering-asyncapi-first) is one that names nothing.
- With the proxy in place, under JIT, `/openapi/events.json`, the name of an AsyncAPI document only, answered 200 with an OpenAPI document of every endpoint.
- Bielu's analyzer BASYNC010 compares the calls within one method body only, and never fired in these runs _(single source)_.
- No open upstream issue was found, and nothing was reported.

### Registering AsyncAPI first

The build writes its files through a tool, `GetDocument.Insider`, that runs the application. Microsoft documents [checking the entry assembly's name](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-11.0#customize-runtime-behavior-during-build-time-document-generation) to tell that run apart _(single source)_. Registering AsyncAPI first, and in that run alone calling OpenAPI's public [`AddOpenApiCore()`](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/OpenApi/src/Extensions/OpenApiServiceCollectionExtensions.cs#L114-L136) before it, was run with Microsoft.AspNetCore.OpenApi 11.0.1, Microsoft.Extensions.ApiDescription.Server 11.0.1 and Bielu 3.6.2:

- **Without `PublishAot`** the build wrote both kinds of file, with one document and with six, and every OpenAPI and AsyncAPI endpoint answered 200 under JIT and native AOT. `AddOpenApiCore()` registers the providers and no document. `AddOpenApi()` in its place added a `v1` file that the running application does not serve _(single source)_.
- **With `PublishAot`** the build itself fails. The property writes `IsDynamicCodeSupported=false` into the runtime configuration, the tool [runs the application with it](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/Tools/dotnet-getdocument/src/Commands/InvokeCommand.cs#L109-L114), and Bielu's proxy throws. Every order that installs the proxy failed this way. AsyncAPI first without the extra call built, but wrote no AsyncAPI files. The native compiler refuses `DynamicCodeSupport=true`.

Two additions made every registration order tried work, at build time and under native AOT:

- **A module initializer in the executable** that loads `Bielu.AspNetCore.ApiDescriptions` first while the files are written. The tool [uses the first loaded assembly that has a document provider](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/Tools/GetDocumentInsider/src/Commands/GetDocumentCommandWorker.cs#L205-L216), so it asks Bielu's, which lists every document without the proxy. In a library the initializer ran too late, so LaunchPad could ship it only as a template written into the application. It rests on the order of `AppDomain.GetAssemblies()`, which was found documented nowhere, and on that path an `--openapi-version` option is [not passed on](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/Tools/GetDocumentInsider/src/Commands/GetDocumentCommandWorker.cs#L355-L366): the file was OpenAPI 3.2.0 instead of 3.0.4.
- **Putting back what `AddAsyncApi` removed**, comparing service descriptors by reference and naming no type. At run time this made the order irrelevant, including an `AddOpenApi` the application calls before `ConfigureDovetail()`, which a joint can see through the public keyed `IOpenApiDocumentProvider`. It also fixed the JIT bug above.

**Ordering joints does not replace them.** Dovetail sorts joints [by `Priority`, then visits their `Before` and `After` edges](https://github.com/RocketSurgeonsGuild/Dovetail/blob/v0.9.1/src/Joinery.Dovetail/Infrastructure/DovetailResolver.cs#L25-L109). `[BeforeJoint<OpenApiJoint>]` orders a joint against `OpenApiJoint` only: the joints that register LaunchPad's documents are [internal templates](../../foundation/src/Foundation/build/LaunchPadOpenApiDocumentsJoint.cs.template#L21) that cannot be named, and a library's internal joint that called `AddOpenApi` ran before it in a test. `Priority => int.MinValue` ran first, by convention only. No joint runs before what the application registers ahead of `ConfigureDovetail()`.

Two more findings of these runs:

- In `Sample.Minimal`, with `SystemJsonTextJoint`, the AsyncAPI document failed with `NoMetadataForType` until the event's type was in a JSON context, as [ADR-0007](../adr/0007-no-json-reflection.md) expects _(single source)_.
- `Microsoft.Extensions.ApiDescription.Server` writes no files when a project with `TargetFrameworks` is built or published with `-f`, so a native AOT publish through [`build/Samples.cs`](../../build/Samples.cs#L73-L84), which passes a framework, would write none. This was read in its targets and seen in one publish; `Samples.cs` itself was not run _(single source)_.

### The warnings

The publish gave 20 trimming and AOT warnings, mostly in ByteBard.AsyncAPI. A similar application without Bielu gave none _(single source)_. Bielu's own remain whichever provider is used, because [`AddAsyncApi` refers to the reflection one](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi/Extensions/AsyncApiServiceCollectionExtensions.cs#L117-L132).

LaunchPad's [`verify.sh`](../../foundation/test/Api/Aot/verify.sh) fails on this. `Packages.Aot` accepts only origins [listed as known](../../foundation/test/Api/Aot/Packages.Aot/dependency-warnings.txt), one today, and `Api.Aot.Server` accepts none.

### Build-time files

`Microsoft.Extensions.ApiDescription.Server`, which LaunchPad's samples already use for OpenAPI, wrote both kinds in one build. Where an AsyncAPI document has the same name as an OpenAPI one, its file gets an `asyncapi-` prefix. It also works for a worker without HTTP endpoints, but the build starts the application's hosted services ([section 9](#the-document-of-a-worker)).

## 6. Other ways to write the document

| Option                                                                                                        | Writes       | Targets          | State                                                                                                                      |
| ------------------------------------------------------------------------------------------------------------- | ------------ | ---------------- | -------------------------------------------------------------------------------------------------------------------------- |
| Bielu 3.6.2                                                                                                   | 2.6.0, 3.1.0 | net10.0, net11.0 | Active. The only generator found that targets net11.0, writes 3.1 and claims native AOT support                            |
| [ByteBard.AsyncAPI.NET 4.0.0](https://github.com/ByteBardOrg/AsyncAPI.NET/tree/v4.0.0) alone                  | 2.6.0, 3.1.0 | up to net10.0    | Object model only: no schemas, endpoint or build-time files. Throws under native AOT without Bielu's directives, and warns |
| No library                                                                                                    | 3.1.0        | any              | Run once on a small record, with no AOT warnings. The output passes the official schema                                    |
| [Neuroglia 3.0.6](https://api.nuget.org/v3/registration5-gz-semver2/neuroglia.asyncapi.generation/index.json) | 2.6.0, 3.0.0 | net8.0, net9.0   | Reflection based, no release since 2025-04-08                                                                              |
| [Saunter 0.13.0](https://api.nuget.org/v3/registration5-gz-semver2/saunter/index.json)                        | 2.4.0        | net6.0           | Stalled since 2024-01-16                                                                                                   |

"No library" means `JsonObject` and System.Text.Json's schema exporter over a JSON context. It removes the conflict and the warnings of [section 5](#5-native-aot-and-the-openapi-conflict). LaunchPad would then own what Bielu provides: shared schemas, unions, descriptions, rules, the endpoint and build-time files. None of that was tried.

ASP.NET Core offers nothing here. AsyncAPI for SignalR is [an open request in the backlog](https://github.com/dotnet/aspnetcore/issues/64777), and an eventing framework was [closed as not planned](https://github.com/dotnet/aspnetcore/issues/53219).

## 7. The viewer

Scalar.AspNetCore 3.6.0, [which LaunchPad pins](../../Directory.Packages.props#L148), [lists AsyncAPI documents itself](https://github.com/scalar/scalar/blob/78887abff85d1544a8291813007373c78ac5ff5d/integrations/dotnet/shared/src/Scalar.Shared/Extensions/ScalarOptionsExtensions.cs#L872-L947) with `AddAsyncApiDocuments`. Its default route is the same as Bielu's, and it [is marked AOT compatible](https://github.com/scalar/scalar/blob/78887abff85d1544a8291813007373c78ac5ff5d/integrations/dotnet/aspnetcore/src/Directory.Build.props).

- Scalar's docs say its AsyncAPI support is [still a work in progress](https://github.com/scalar/scalar/blob/78887abff85d1544a8291813007373c78ac5ff5d/documentation/asyncapi.md). In a browser it showed channels, operations, messages, servers and bindings. It hides `x-` fields unless `ShowExtensions` names them.
- An OpenAPI and an AsyncAPI document both named `internal` open correctly but have the same label in the picker, so they need different titles _(single source)_.
- Bielu's Scalar packages are not viewers. They are [shared code for optional consoles](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi.Scalar/PACKAGE.md) that call hubs or brokers.
- Scalar's mock server treats an `https` channel as server-sent events [only if it has a `receive` operation](https://github.com/scalar/scalar/blob/78887abff85d1544a8291813007373c78ac5ff5d/packages/mock-server/src/transports/sse.ts#L22). A correct document, where the server has `send`, would not be mocked unless its server protocol is `sse`.

No client generator in the guild reads AsyncAPI. [Chirograph](https://github.com/RocketSurgeonsGuild/Chirograph/blob/921f2807b415b57e3fce954e45a0df758bbf9021/plans/chirograph.md) generates from OpenAPI only and has no plan to change that.

## 8. Server-sent events, SignalR and brokers

### Server-sent events

- **They are already described.** ASP.NET Core 11 writes OpenAPI [3.2 by default](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/OpenApi/src/Services/OpenApiOptions.cs#L36-L38) and gives a typed `TypedResults.ServerSentEvents` response [its item schema](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/OpenApi/src/Services/OpenApiDocumentService.cs#L447-L574). An endpoint LaunchPad generates would be in both documents unless it is left out of one.
- **They fit the house rules.** The result [uses the HTTP JSON options' metadata](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/Http/Http.Results/src/ServerSentEventsResult.cs), and it ran under native AOT.
- **The event name needs care.** For unions and polymorphic types OpenAPI lists event names that are not sent unless the code sets them. _(Single source)_
- **One direction only.** A server can send events this way, not receive them. Receiving would mean the application is another server's client. This is inference, not a finding.

### SignalR

- A mapped hub exposes its route and type, [not its methods or what it sends](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/SignalR/server/Core/src/HubMetadata.cs).
- `Hub<T>`, whose interface lists what is sent, [requires dynamic code](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/SignalR/server/Core/src/Hub%60T.cs#L13) and [throws under native AOT](https://learn.microsoft.com/aspnet/core/release-notes/aspnetcore-9.0?view=aspnetcore-11.0#signalr). A generator could still read such an interface and write a sender that avoids `Hub<T>`. That is an idea, not something tried.
- SignalR has [its own JSON options](https://github.com/dotnet/aspnetcore/blob/v11.0.1/src/SignalR/common/Protocols.Json/src/JsonHubProtocolOptions.cs#L17). LaunchPad's JSON context has to be given to them too, or the description and the wire can differ and ADR-0007 is broken.
- Microsoft ships no SignalR source generator.

### Brokers

Azure Service Bus, the first transport, has [its own section](#9-carrying-events-over-azure-service-bus). This table compares broker libraries in general.

| Library                                                                                                                       | Licence                                                                                                                     | What it can list                                                                                                                                                                                     | Native AOT                                                                                                                                            |
| ----------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| [Wolverine 7.2.0](https://api.nuget.org/v3-flatcontainer/wolverinefx/7.2.0/wolverinefx.nuspec)                                | MIT                                                                                                                         | Handled and marked messages with their routes, [at run time](https://github.com/JasperFx/wolverine/blob/1f41c99c1d7de89fb7b2b1842558d6ae047ce041/src/Wolverine/Runtime/IWolverineRuntime.cs#L72-L82) | Declared, [with caveats](https://github.com/JasperFx/wolverine/blob/1f41c99c1d7de89fb7b2b1842558d6ae047ce041/docs/guide/aot.md). Ran with Service Bus |
| [Mocha 16.8.3](https://api.nuget.org/v3-flatcontainer/mocha/16.8.3/mocha.nuspec)                                              | MIT                                                                                                                         | Routes in both directions, [at run time](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/src/Mocha/src/Mocha/Runtime/IMessagingRuntime.cs), and published types from its own generator   | Declared for its core packages only. Ran with Service Bus                                                                                             |
| [Dapr.Messaging 1.19.1](https://api.nuget.org/v3-flatcontainer/dapr.messaging/1.19.1/dapr.messaging.nuspec) _(single source)_ | Apache-2.0                                                                                                                  | [Subscriptions only](https://github.com/dapr/dotnet-sdk/blob/v1.19.1/src/Dapr.Messaging.Abstractions/Subscribe/IDaprMessagingSubscriberRegistry.cs)                                                  | Not verified                                                                                                                                          |
| [Rebus 8.11.0](https://api.nuget.org/v3-flatcontainer/rebus/8.11.0/rebus.nuspec) _(single source)_                            | MIT                                                                                                                         | No public list                                                                                                                                                                                       | Not declared                                                                                                                                          |
| [NServiceBus 10.2.11](https://api.nuget.org/v3-flatcontainer/nservicebus/10.2.11/nservicebus.nuspec) _(single source)_        | [RPL-1.5 or commercial](https://github.com/Particular/NServiceBus/blob/05f91f032e302e151ddd58261a705c7f72e88749/LICENSE.md) | Handled messages, at startup                                                                                                                                                                         | [Merged for 10.3.0](https://github.com/Particular/NServiceBus/pull/7929), not on NuGet                                                                |
| [MassTransit 9.3.1](https://api.nuget.org/v3-flatcontainer/masstransit/9.3.1/masstransit.nuspec)                              | [Commercial](https://massient.com/license); v8 support [ends 2026-12-31](https://massient.com/)                             | Receive endpoints                                                                                                                                                                                    | Not declared                                                                                                                                          |

- **Plain clients** (RabbitMQ, Kafka, Azure Service Bus) cannot say what the application sends or receives. Some can list what exists on a live broker, for example [Kafka's topics](https://github.com/confluentinc/confluent-kafka-dotnet/blob/v2.16.0/src/Confluent.Kafka/IAdminClient.cs#L78-L87), but not which topics this application uses, in which direction or with which types. A broker is not there at build time either.
- **Wolverine is the only technology Bielu discovers by itself**, from [the running application](https://github.com/bielu/Bielu.AspNetCore.ApiDescriptions/blob/v3.6.2/src/Bielu.AspNetCore.AsyncApi.Wolverine/WolverineDocumentTransformer.cs) and partly by reflection. Bielu builds against WolverineFx 6.41.0; use with 7.2.0 was not tried.
- **Wolverine and Mocha bring their own handlers**, and Mocha its own mediator, which bears on [ADR-0012](../adr/0012-keryx-is-the-mediator.md). Both can be reduced to one forwarder for each event that sends it through Keryx, with Mocha's mediator not registered.

If LaunchPad declares events itself, what a library can list matters less: the declaration is the source, and the library only carries the event.

## 9. Carrying events over Azure Service Bus

This section covers Azure Service Bus as the first transport. The decisions it takes as given are [recorded](#11-open-decisions): events are plain types in a contracts assembly, an event host lists them, a received event has exactly one handler reached through Keryx, and LaunchPad's own code talks to Service Bus and owns an outbox and an inbox on Entity Framework Core (EF Core). Wolverine and Mocha were compared before that was decided.

Everything ran against [Microsoft's emulator](#testing) on macOS arm64, never against a real Azure namespace. Versions: Azure.Messaging.ServiceBus 7.21.0 (7.20.1 with Wolverine and Mocha), WolverineFx 7.2.0, Mocha 16.8.3, EF Core 11.0.1 and Keryx 0.2.2. The inbox and the lease-based outbox ran on PostgreSQL 18.3 (Npgsql's EF Core provider 11.0.0) and SQL Server 2025, in containers. A statement with no link was run in a throwaway application.

### From a received event to its handler

Keryx requires a request to be [handled in the assembly that declares it](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/docs/future-requirements.md#L7-L14), and an event shared by two services is declared in neither. That rules out two obvious shapes:

- **The event as the Keryx request.** In a shared contracts assembly it is an error ([KRX001](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/src/Keryx.Analyzers/Diagnostics/Descriptors.cs#L32-L38)), and so is a handler for it elsewhere ([KRX023](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/src/Keryx.Analyzers/Diagnostics/Descriptors.cs#L265-L272)). With both suppressed it builds and throws when sent.
- **One generic request, `Received<TEvent>`.** Keryx [rejects generic requests](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/src/Keryx.Analyzers/Diagnostics/MessageTypeAnalyzer.cs#L177-L186) (KRX012). A change to Keryx that allows it is [below](#writing-the-request).

What works is a request of its own for each event, beside its handler in the receiving service. The event stays a plain type with no reference to Keryx:

```csharp
// IReceived<TEvent> is an interface that extends Keryx's IRequest.
public static partial class OnRocketLaunched
{
    [Validate]
    public sealed partial record Message([property: ValidateNested] RocketLaunched Event, EventContext Context) : IReceived<RocketLaunched>;

    private static ValueTask Handle(Message message) => ...;
}
```

It ran in a host and in a referenced library, under JIT and native AOT, with LaunchPad's validation and other behaviors. What follows from it:

- **LaunchPad's source generator cannot write that request in its ordinary output**, nor only its interface. Keryx does not see another generator's output, so the build passes and the first send throws. The ways that worked are [below](#writing-the-request).
- **"Exactly one handler" is only partly checked.** Keryx makes a request with no handler (KRX001) or two (KRX005) an error, but its missing-handler analyzer [skips generated code](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/src/Keryx.Analyzers/Diagnostics/MissingHandlerAnalyzer.cs#L26), so a request written as generated gets no KRX001. An event with no request, or with two, gets no diagnostic, so LaunchPad would have to report that from the event host.
- **An application that only sends** gets no Keryx diagnostic, as long as the event is a plain type.
- **The event's rules can be skipped silently.** They run only if the request says `[Validate]` and its event member `[ValidateNested]`. LPAD3002 warns when `[Validate]` alone is missing; without both, or without `[ValidateNested]`, nothing warns.
- **`[ValidateNested]` on an event with no rules** builds without a diagnostic and then throws on every send, because no validator is registered for the event. A generator that cannot see types cannot tell whether an event has rules.
- **A validator of LaunchPad's own** for the request, which validates the event when the event has a validator and passes it otherwise, worked without either attribute and with [`LaunchPadValidatorBehavior`](../../foundation/src/Foundation/build/LaunchPadValidatorBehavior.cs.template) unchanged. Its failures name the event's members (`Name`), where the attributes give `Event.Name`. A missing registration would skip validation silently too.
- **One scope per message.** Behaviors and handler run in the scope `ISender` was resolved from, and Keryx [creates none](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/Readme.md#L550-L555). A `DbContext` shared by the handler, an inbox and an outbox follows that scope.
- **A behavior can be limited to received events**, and can read the message ID and delivery count from the request.
- **A failed validation is an exception.** A request with no response [throws `ValidationFailedException`](../../foundation/src/Foundation/build/LaunchPadValidatorBehavior.cs.template#L53-L70). If the receiver lets it escape, Service Bus delivers the same invalid event again until the limit. It can be thrown by the call to `Send` itself, before there is a task to await _(single source)_.

**Duplicates.** LaunchPad's [idempotency behavior](../adr/0016-idempotency-is-a-mediator-behavior.md) is not an inbox as it stands:

- It does not run for a request with no response, and [no diagnostic says so](../../foundation/src/Analyzers/Mediator/IdempotentRequestGenerator.cs#L97-L98).
- With a union response it skips duplicates, but a delivery count in the request changes the [hash it compares](../../foundation/src/Foundation/build/LaunchPadIdempotencyBehavior.cs.template#L131-L137), so a redelivery is answered as a misused key. A process that dies in a handler leaves the key in use until it expires, 24 hours by default.
- Its [default store](../../foundation/src/Foundation/build/LaunchPadHybridCacheIdempotencyStore.cs.template#L12-L17) can lose entries. ADR-0016 expects an application that needs more to replace the store.

A behavior limited to received events that writes the event's ID in the handler's transaction is [the inbox](#the-inbox).

### Writing the request

Five ways were run, each with LaunchPad's validation, under JIT and native AOT:

| Way                                        | What the application writes                    | Main cost                                                                               |
| ------------------------------------------ | ---------------------------------------------- | --------------------------------------------------------------------------------------- |
| An MSBuild task before compilation         | `[Receives<T>]` and the handler                | The editor and `dotnet watch` see a new handler only after a build                      |
| Roslyn's pre-compilation output            | `[Receives<T>]` and the handler                | An API marked experimental, which reads source as text                                  |
| A generic request, after a change to Keryx | The handler, taking `Received<RocketLaunched>` | Reverses decisions recorded in Keryx, and needs a Keryx release                         |
| An analyzer with a code fix                | The request too, written once by the fix       | The request is the application's code and can drift                                     |
| LaunchPad dispatching itself               | The handler                                    | Behaviors see one request type, and LaunchPad reimplements what Keryx does for handlers |

**An MSBuild task before compilation.** A task that runs before `CoreCompile` wrote one file into `obj` and added it to the compilation. Keryx generated the dispatch, and LaunchPad's validation rejected an invalid event, for a handler in the host and in a referenced library, with no IL warnings in the native AOT publish.

- **Reading syntax alone cannot know an event's full name.** Copying the name as written, with the file's usings, bound the wrong type silently in two cases: a type of the same short name declared in the handler's file, and an event named `Message`. It also missed a handler behind an attribute alias, and two handlers for one event.
- **Compiling the project's sources inside the task** resolved all of these. It took about 430 ms on every build of a 1,000-file project, design-time builds included, against about 50 ms for syntax alone _(single source)_. It cannot see types other generators write, and in a fresh clone the editor's first design-time build runs before the references exist.
- **The file must not be marked generated.** As a `.g.cs` file the request built without a handler and threw on the first send. [Dovetail's templates write `.g.cs`](https://github.com/RocketSurgeonsGuild/Dovetail/blob/v0.9.1/src/Joinery.Dovetail/build/Joinery.Dovetail.Templates.targets#L147), so a template loses KRX001 too, and it can express a request for each event only from MSBuild items, not from a C# event host. As a plain file it meets the application's style rules, and `dotnet format` rewrote it. A header that disables warnings and then restores KRX001 and KRX005 silenced the style warnings and kept Keryx's _(single source)_.
- **The editor lags.** The Roslyn language server (5.13.0-1.26514.10) ran the task when the project loaded, never when a file was edited or saved, so a new handler showed CS0246 for `Message` until a build. `dotnet watch` reloaded changed handler bodies, but stopped on that error when a handler was added, until a restart. The output has to be one fixed file: the language server did not pick up a new one. Visual Studio and Rider were not tried.

**Roslyn's pre-compilation output.** [`RegisterPreCompilationSourceOutput`](https://github.com/dotnet/roslyn/blob/main/docs/features/pre-compilation-source-outputs.md) adds source that every generator's ordinary phase sees. A 57-line generator that reads `[Receives<T>]` wrote the request for Keryx 0.2.2 unchanged, and it ran from a referenced library too. In the VS Code C# language server the request behaved like hand-written code while typing, or after saving in its Balanced mode.

- **It is marked experimental** (RSEXPERIMENTAL007). The API was [approved and its tracking issue is open](https://github.com/dotnet/roslyn/issues/83089), with no date for removing the mark. It is in the compiler of every .NET 11 SDK, and [Razor uses it](https://github.com/dotnet/roslyn/blob/main/src/Razor/src/Compiler/Microsoft.CodeAnalysis.Razor.Compiler/src/SourceGenerators/RazorSourceGenerator.cs#L137-L138). LaunchPad's analyzers already [compile against Roslyn 5.12](../../Directory.Packages.props#L87); Keryx compiles against [5.0](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/Directory.Packages.props#L24-L25).
- **It reads text.** The phase can read neither syntax trees nor types and [cannot report diagnostics](https://github.com/dotnet/roslyn/blob/main/docs/features/pre-compilation-source-outputs.md). The prototype passed the source files in as additional files and matched the attribute as text, so it has the syntax-only failures above. Its build cost was too small to measure on 3,000 files.
- An open Roslyn issue reports that such runs [may poison the compilation cache](https://github.com/dotnet/roslyn/issues/86062). It was not seen _(single source)_.

**A generic request, after a change to Keryx.** A patch of about 80 lines, outside tests, lets a generic request marked `[GenericRequest]` be handled in its closed forms. LaunchPad would ship one `Received<TEvent>`, and nothing would be written for each event. It ran with a behavior limited to received events and under native AOT, and Keryx's 2,158 tests passed with it, plus 14 new ones. It reverses Keryx's recorded decisions: generic requests are a [non-goal of v1](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/docs/adr/0001-keryx-mediator.md#L258), [a generic base with sealed closed subtypes](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/docs/adr/0001-keryx-mediator.md#L430-L431) is the supported pattern, and it brings back the cross-assembly KRX005 that [OQ-60](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/docs/adr/open-questions-v1.md#L2078) dropped. The handler in a referenced library was not run again _(single source)_.

**An analyzer with a code fix** reported a received event with no request, and `dotnet format analyzers` wrote the class, the request and a handler stub, which Keryx and LaunchPad's validation accepted. It uses no experimental API _(single source)_.

**LaunchPad dispatching itself**, through one ordinary request whose one Keryx handler calls generated code, ran on Keryx unchanged. Behaviors then see only that request, never the event's type, and LaunchPad's generator would have to reimplement service injection, return types and the handler checks.

**What every way needs.** With the pre-compilation output and with the generic request, Keryx reported nothing for a received event without a handler: the build passed and the first send threw. LaunchPad has to report that from the event host, together with two handlers for one event. In the illustrative shape, a class `On{Event}` with a nested `Message`, two events of the same short name map to one class, and a misspelled class gives only CS0246 for `Message`. A handler in a referenced library cannot rely on the host's list, because Keryx needs the request beside its handler. Roslyn has no general way to order generators, and [the proposal](https://github.com/dotnet/roslyn/issues/57239) has been open since 2021 _(single source)_.

### Which library

Three ways were run from code shaped as LaunchPad would generate it, each with Keryx as the only mediator in use:

|                                    | Own code on Azure.Messaging.ServiceBus                                                                            | Wolverine 7.2.0                                                                                                                     | Mocha 16.8.3                                                                                                                                                                                              |
| ---------------------------------- | ----------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Licence                            | [MIT](https://api.nuget.org/v3-flatcontainer/azure.messaging.servicebus/7.21.0/azure.messaging.servicebus.nuspec) | [MIT](https://github.com/JasperFx/wolverine/blob/V7.2.0/LICENSE)                                                                    | [MIT](https://api.nuget.org/v3-flatcontainer/mocha/16.8.3/mocha.nuspec)                                                                                                                                   |
| Outbox                             | LaunchPad writes and owns it                                                                                      | Part of it, [seven databases](https://github.com/JasperFx/wolverine/blob/V7.2.0/docs/guide/durability/index.md); PostgreSQL was run | Part of it, [PostgreSQL only](https://github.com/ChilliCream/graphql-platform/issues/11035)                                                                                                               |
| Registration without its generator | Not applicable                                                                                                    | [`AddMessageHandler`](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Wolverine/WolverineOptions.cs#L592-L614), public        | [`ConsumerFactory`](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/src/Mocha/src/Mocha/ConsumerFactory.cs), public but hidden from editors                                                   |
| Receiving under native AOT         | Ran, no warnings                                                                                                  | Ran, no warnings                                                                                                                    | Ran, no warnings                                                                                                                                                                                          |
| Outbox under native AOT            | Ran on three databases                                                                                            | Ran, with limits                                                                                                                    | Ran, with types rooted by hand                                                                                                                                                                            |
| Receives from                      | Subscription or queue                                                                                             | Subscription or queue                                                                                                               | [A queue of its own](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/src/Mocha/src/Mocha.Transport.AzureServiceBus/Topology/AzureServiceBusSubscription.cs) that the subscription forwards to |
| A failed event ends in             | The broker's dead-letter queue                                                                                    | Depends on the listener mode                                                                                                        | [Its own `_error` queue](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/src/Mocha/src/Mocha/Middlewares/Receive/ReceiveFaultMiddleware.cs)                                                   |

**Own code.** The client [declares AOT compatibility](https://github.com/Azure/azure-sdk-for-net/blob/4e4c19469fe598b9f28a73d065514106985e7560/sdk/servicebus/Azure.Messaging.ServiceBus/src/Azure.Messaging.ServiceBus.csproj) and published without warnings, so the work is the outbox and the receiver's edge cases. The spike has 433 lines and no inbox, retry delay, options, metrics, health check or generator. Its author estimates 1,200 to 1,800 lines of run-time code, 800 to 1,500 of generator and analyzers, and at least as many of tests. That is a judgement, which nothing here can confirm.

**Wolverine.** What generated code would have to handle:

- The default listener mode [completes a message on receipt](https://github.com/JasperFx/wolverine/blob/V7.2.0/docs/guide/messaging/transports/azureservicebus/performance.md). With Wolverine's dead-letter queue missing, a failing message was lost. Inline mode and the durable inbox kept it.
- With nothing set, it does not start in the Development environment, because it expects Roslyn. [`TypeLoadMode.Static`](https://github.com/JasperFx/wolverine/blob/V7.2.0/docs/guide/codegen.md) fixes that.
- Its [CloudEvents mapper](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Wolverine/Runtime/Interop/CloudEventsMapper.cs) fails with JSON reflection off. A small custom mapper worked.
- After a broker outage it put a [ping message](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Wolverine/Envelope.Internals.cs#L610-L624) on the real topic, and a subscriber received it.
- A message of an unknown type is [logged and dropped](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Wolverine/WolverineOptions.cs#L50-L63) by default, not dead-lettered.
- Its inbox recognized a duplicate only when the message ID was a GUID.
- Its EF Core package [brings Roslyn and EF Core's design-time packages](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Persistence/Wolverine.EntityFrameworkCore/Wolverine.EntityFrameworkCore.csproj) into the output: 152 assemblies, against 65 without it and 8 for the Azure client alone. The outbox also worked without that package, [through public types](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Persistence/Wolverine.RDBMS/DatabaseEnvelopeTransaction.cs#L10-L46).
- CritterWatch, a separate monitoring console, [needs a commercial licence](https://www.nuget.org/packages/CritterWatch/2.1.0/License) in production. Nothing here used it.

**Mocha.** What weighs on it:

- Only its core packages declare AOT compatibility, not the Service Bus transport, the outbox or the EF Core packages.
- Its docs call the registration its generator writes [an implementation detail](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/website/content/docs/mocha/handler-registration.md).
- It needs rights to manage the namespace at startup. Even with `AutoProvision(false)` it [creates a reply queue](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/src/Mocha/src/Mocha.Transport.AzureServiceBus/Topology/AzureServiceBusRoutingStrategy.cs#L108-L118), and the host did not start when it could not. Its [docs](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/website/content/docs/mocha/transports/azure-service-bus.md) say otherwise.
- It is young. The [first stable release](https://api.nuget.org/v3/registration5-gz-semver2/mocha/index.json) was on 2026-04-30 and the [Service Bus transport's](https://api.nuget.org/v3/registration5-gz-semver2/mocha.transport.azureservicebus/index.json) on 2026-08-28. Version 16.8, a minor one, has a [migration guide](https://github.com/ChilliCream/graphql-platform/blob/16.8.3/website/content/docs/mocha/migration/migrate-from-16-7-to-16-8.md). A [fix for message loss](https://github.com/ChilliCream/graphql-platform/pull/11473) is open.

**Others**, read but not run:

| Library                                | Licence                                                                                                                     | Against the decisions                                                                                                                                                                                                                                     |
| -------------------------------------- | --------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| NServiceBus 10.2.11                    | [RPL-1.5 or commercial](https://github.com/Particular/NServiceBus/blob/4e0a6fd0107e9141593332384e22f906749aceec/LICENSE.md) | Native AOT work is [merged for 10.3.0](https://github.com/Particular/NServiceBus/pull/7929), which is not on NuGet                                                                                                                                        |
| MassTransit 9.3.1                      | [Commercial](https://massient.com/license), with a licence key                                                              | Has an [EF Core outbox](https://masstransit.massient.com/configuration/middleware/outbox/) and a net11.0 build. AOT not verified                                                                                                                          |
| Dapr                                   | Apache-2.0                                                                                                                  | Its [outbox](https://docs.dapr.io/developing-applications/building-blocks/state-management/howto-outbox/) covers only state saved through Dapr, not a `DbContext`                                                                                         |
| Rebus 8.11.0 _(single source)_         | MIT                                                                                                                         | SQL Server outbox [can share an EF Core transaction](https://github.com/rebus-org/Rebus.SqlServer/blob/26638a6f1bc6c71d37227a4934c534f8f8e3a5d2/RebusOutboxWebAppEfCore/Startup.cs#L131). [No native AOT](https://github.com/rebus-org/Rebus/issues/1095) |
| SlimMessageBus 3.6.1 _(single source)_ | Apache-2.0                                                                                                                  | [EF Core outbox](https://github.com/zarusz/SlimMessageBus/blob/978353bd2d609ae3c912d27411861345bfbf173c/docs/plugin_outbox.md) for SQL Server and PostgreSQL. No AOT claim                                                                                |
| Brighter 10.8.2 _(single source)_      | MIT                                                                                                                         | Outboxes for many databases. [AOT not supported](https://github.com/BrighterCommand/Brighter/issues/3743), and it is a mediator itself                                                                                                                    |
| CAP 10.1.1 _(single source)_           | MIT                                                                                                                         | Outbox on EF Core transactions. [Compiles expressions at run time](https://github.com/dotnetcore/CAP/blob/35616731defa0b0b90289b232a50c8342450427c/src/DotNetCore.CAP/Internal/ObjectMethodExecutor/ObjectMethodExecutor.cs#L165)                         |

An outbox library on its own would also fit, with the plain client behind it. [ZeroAlloc.Outbox 5.0.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Outbox/blob/3451279e5bf7f432b6df9802e04bc829e1be70e0/README.md) has the closest shape (source generated, an EF Core store, one method to send with), but it dates from April 2026, has one author and was not run. The others found are as young, or are mediators or buses themselves _(single source)_.

### The outbox

**Native AOT is limited by EF Core, not by Service Bus.** This holds for every EF Core outbox, whoever writes it:

- Microsoft calls EF Core's native AOT support [highly experimental and not suited for production](https://github.com/dotnet/EntityFramework.Docs/blob/6f80bb51a523b1b48a960f0e5479c61bee5835cb/entity-framework/core/performance/nativeaot-and-precompiled-queries.md). It needs a [compiled model](https://github.com/dotnet/efcore/blob/v11.0.1/src/EFCore/Properties/CoreStrings.resx#L1364-L1369).
- Every LINQ query must be precompiled, and one that cannot be fails the publish. Setting a constant with `ExecuteUpdateAsync`, as an outbox does to claim a row, [crashes the precompiler](https://github.com/dotnet/efcore/issues/39271). `SaveChanges` and plain SQL need no precompiled query, and an outbox can be written with those alone.
- On PostgreSQL an entity with a `DateTime` or `DateTimeOffset` column fails with "missing native code". That includes the application's own entities. Mocha's outbox ran after the affected comparers were rooted by hand. The same entity works on SQLite, and SQL Server was not tried.
- The publish gives hundreds of warnings from EF Core. LaunchPad's [`verify.sh`](../../foundation/test/Api/Aot/verify.sh) accepts only origins listed as known.

**What each outbox did:**

- _Own code:_ on SQLite, PostgreSQL and SQL Server, under native AOT, every committed event arrived, none that was rolled back did, and the outbox ended empty. The spike stored its times as numbers, which is why it did not meet the PostgreSQL failure above.
- _Wolverine:_ it joins an ordinary `DbContext`, in one of two modes. With its tables [mapped into the context](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Persistence/Wolverine.EntityFrameworkCore/WolverineEntityCoreExtensions.cs#L532-L551) it does not run under native AOT. Without, EF Core's `EnableRetryOnFailure` throws, and publishing followed by a plain `SaveChangesAsync` loses the application's own data without an error. Its tables are created by its own tooling, not by EF Core migrations.
- _Mocha:_ publishing outside a transaction throws. Its inbox handled a repeated message once.
- _After a crash_ between commit and send, Wolverine sent the message about 75 seconds later, once it [considered the dead process stale](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Wolverine/DurabilitySettings.cs#L981-L1054). The timings can be set.

**If LaunchPad writes it**, these came up:

- **Several senders or one.** Claiming rows needs different SQL for each database, and the obvious PostgreSQL statement claimed nearly every row twice. A lease held by one active sender used the same SQL everywhere, claimed nothing twice and keeps order, but allows one sender per outbox.
- **Order can be lost on the way out.** PostgreSQL shows the sender a later event while an earlier transaction is still open. SQL Server with `READ_COMMITTED_SNAPSHOT` (RCSI) off blocks the sender until that transaction ends. Waiting on one failed row lets later events pass it; waiting on the whole destination does not.
- **Duplicates remain.** A crash after sending and before deleting the row sends the event again. Service Bus [duplicate detection](https://github.com/MicrosoftDocs/azure-docs/blob/f7b00714dc559976c34e092517f43fa29f577669/articles/service-bus-messaging/duplicate-detection.md) caught it, for a window of 10 minutes by default and not in the Basic tier. Its [transactions](https://github.com/MicrosoftDocs/azure-docs/blob/f7b00714dc559976c34e092517f43fa29f577669/articles/service-bus-messaging/service-bus-transactions.md) do not include a database, so a receiver needs an inbox or a handler that can run twice. Under `EnableRetryOnFailure`, a commit whose answer was lost wrote the outbox row twice with the same event ID, as EF Core [documents for any retried commit](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency#transaction-commit-failure-and-the-idempotency-issue).
- **LaunchPad has only SQLite today.** It is the only provider in [`Directory.Packages.props`](../../Directory.Packages.props#L199-L200). The [samples](../../sample/Sample.Core/DataJoint.cs#L22-L34) and [test helpers](../../sample/test/Sample.Minimal.Tests/Helpers/SqliteExtension.cs#L11-L23) share one open in-memory connection, on which a background sender read an event that was not committed.

**The lease, on PostgreSQL and SQL Server.** One active sender holding a lease row, written as the same LINQ for both databases with times taken from the database's clock (EF Core wrote `now()` and `GETUTCDATE()`):

- 16 instances that asked for a free lease at once had one winner in each of 100 rounds.
- When the holder was killed, another took over after about 5 seconds, the lease's length, with nothing lost and at most one batch of 10 sent twice.
- With one instance's clock 60 seconds ahead, both sent the same 50 events when times came from the application, and none twice when they came from the database.
- An event committed late by a slow transaction was still sent. On SQL Server with RCSI off, the open transaction blocked the sender until it ended; reading `WITH (READPAST, READCOMMITTEDLOCK)` passed it. Under RCSI [`READPAST` skips nothing](https://learn.microsoft.com/sql/t-sql/queries/hints-transact-sql-table?view=sql-server-ver17#arguments) without the second hint. EF Core 11 turned RCSI on for a SQL Server database it created itself; one created otherwise keeps the server's default, which [is off](https://learn.microsoft.com/sql/relational-databases/sql-server-transaction-locking-and-row-versioning-guide?view=sql-server-ver17#locking-and-row-versioning-basics) except in Azure SQL Database.

Three parts had to change:

- **Deleting sent rows on SQL Server.** One `DELETE ... WHERE Sequence IN (...)`, which `ExecuteDelete` writes for `Contains`, waited up to 4.4 seconds on keys locked by writers' open transactions. The sender then lost its lease and another resent: in one run 3,212 of 4,712 committed events were still unsent at the end. One `DELETE` per key (`RemoveRange` and `SaveChanges`) sent every event once in every run, at 11,500 rows a second against 14,500. PostgreSQL did not stall. Why SQL Server waits is not known, and [optimized locking](https://learn.microsoft.com/sql/relational-databases/performance/optimized-locking?view=sql-server-ver17#best-practices-with-optimized-locking) in Azure SQL may change it.
- **A broker outage must count against no event.** Counted against each event, a 5-second outage parked all 300 events after three attempts. Only a refusal of the event itself, such as its size, should park it: a missing topic also reports itself as not transient.
- **The client's retries must fit inside the lease.** With its [default retry options](https://github.com/Azure/azure-sdk-for-net/blob/Azure.Messaging.ServiceBus_7.21.0/sdk/servicebus/Azure.Messaging.ServiceBus/src/Primitives/ServiceBusRetryOptions.cs#L16-L25), one send to a paused emulator took 126 seconds against a 20-second lease, and a cancellation token cut it only to 60. Another instance could take the lease meanwhile.

Also found:

- **Times in SQL.** SQL Server turned `AddSeconds(0.9)` into `DATEADD(second, CAST(... AS int), ...)`, which is 0; `AddMilliseconds` gave 900 ms on both databases. A not-before time stamped by a publisher whose clock ran 3 seconds ahead delayed the event by 3 seconds _(single source)_.
- **Publishing.** `Publish` only adds a row to the scoped `DbContext`, and the application's own `SaveChanges` writes it. An event published and never saved was logged as an error when the scope ended, except after `ChangeTracker.Clear()`, where it was lost silently.
- **Migrations.** The tables reached the application's own migrations through a call in `OnModelCreating`, or through a joint that replaces EF Core's `IModelCustomizer`. With the joint, `migrations add` scaffolded `DropTable` for all three tables once the application added an `IDesignTimeDbContextFactory`, which bypasses the host. A lease row seeded with `HasData` broke a second context that maps the same tables, even excluded from migrations, so the sender should insert the row when it is missing. An application on both databases needs a set of migrations for each, as for any EF Core model.
- **Throughput.** Reading 100 rows at a time, one sender with a transport that costs nothing sent 20,000 to 52,000 events a second on PostgreSQL and 7,600 to 14,500 on SQL Server; one at a time, under 2,600 and 900. The emulator took batches at about 45 messages a second, so a real namespace was not measured _(single source)_.

### The inbox

A Keryx behavior limited to received events (`where TRequest : IReceived`) inserts the event's ID in the handler's `DbContext` and transaction, runs the handler, saves and commits. Keryx wired it into the received events' pipelines only. It ran after validation, which Keryx [orders before](https://github.com/RocketSurgeonsGuild/Keryx/blob/v0.2.2/src/Keryx/Phase.cs#L31-L46) `Caching` and `Transaction`, so an invalid event writes no row.

What held, on PostgreSQL and on SQL Server with RCSI on and off:

- A repeat after commit was skipped, whether the handler saved never, once or several times.
- A second delivery on another instance during the first waited on its ID, then skipped the event, or ran the handler if the first had thrown.
- A handler that throws left neither its row nor its effect, and the redelivery succeeded.
- 1,000 events delivered four times each by 32 workers on two instances were handled 1,000 times.
- With `EnableRetryOnFailure`, the inbox ran one attempt inside EF Core's execution strategy and let the broker redeliver. A commit whose answer was lost was then skipped on redelivery, which is the [manual tracking EF Core suggests](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency#transaction-commit-failure-and-the-idempotency-issue).

What breaks it:

- **A handler that opens its own transaction** fails with "The connection is already in a transaction". An application behavior at `Phase.Transaction` that opens one would fail the same way (inferred, not run).
- **On PostgreSQL, a caught failure of plain SQL.** The transaction is aborted, and the event fails at every delivery; on SQL Server the same handler succeeded. A caught failure of `SaveChanges` is fine on both, because EF Core [rolls back to a savepoint](https://learn.microsoft.com/ef/core/saving/transactions#savepoints), which it does not create on SQL Server connections with MARS.
- **A second `DbContext`** is atomic with the inbox's row only if it shares the connection and the transaction. The inbox has to know which context holds it for each event.
- **An effect outside the database.** If the commit fails after it, the handler runs again.

Also found:

- **SQL for each database pays here.** A portable insert (`INSERT ... SELECT ... WHERE NOT EXISTS`) was correct, but nearly every concurrent repeat raised a unique violation (2,999 of 3,000 on PostgreSQL), each logged by EF Core as an error. `ON CONFLICT DO NOTHING` on PostgreSQL and `UPDLOCK, HOLDLOCK` on SQL Server raised none.
- **Cleanup.** Deleting old IDs 1,000 at a time with `ExecuteDelete` is the same LINQ on both databases. One statement over 200,000 rows held up SQL Server's inserts for about 2 seconds _(single source)_. The IDs must be kept longer than any redelivery, including one resubmitted from the dead-letter queue.
- **Native AOT.** The inbox uses the application's `DbContext`, so a receiver with an inbox falls under [EF Core's limits](#the-outbox). It was not published with native AOT.
- **Its place among behaviors.** The spike ran it between `Caching` and `Transaction`; another prototype at `Caching`, the phase of LaunchPad's [idempotency behavior](../adr/0016-idempotency-is-a-mediator-behavior.md).

### Receiving

Found with the plain client. A library changes some of it.

- **Retries are immediate.** A message whose handler throws [is abandoned at once](https://github.com/Azure/azure-sdk-for-net/blob/4e4c19469fe598b9f28a73d065514106985e7560/sdk/servicebus/Azure.Messaging.ServiceBus/src/Processor/ReceiverManager.cs). Three deliveries took 23 ms, and the [default limit is 10](https://github.com/MicrosoftDocs/azure-docs/blob/f7b00714dc559976c34e092517f43fa29f577669/articles/service-bus-messaging/service-bus-dead-letter-queues.md#maximum-delivery-count), so a short outage can use them all. A delay would be LaunchPad's or the library's.
- **An event that can never succeed** (invalid JSON, an unknown type, a failed validation) can be dead-lettered at once with its reason, which would otherwise read `MaxDeliveryCountExceeded`. Reason and description hold 4,096 characters each.
- **Order needs [sessions](https://github.com/MicrosoftDocs/azure-docs/blob/f7b00714dc559976c34e092517f43fa29f577669/articles/service-bus-messaging/message-sessions.md)**, so every event would need a session ID. With the client's [default idle timeout of 60 seconds](https://github.com/Azure/azure-sdk-for-net/blob/4e4c19469fe598b9f28a73d065514106985e7560/sdk/servicebus/Azure.Messaging.ServiceBus/src/Primitives/ServiceBusRetryOptions.cs#L25), 40 of 120 events were handled in 30 seconds. With one second, all were in four.
- **Shutdown waits for handlers.** One that ignores its cancellation token held shutdown for 8 seconds, past the host's 3-second limit.
- **The client never creates a topic, queue or subscription.** Creating them needs the administration client and [more rights](https://github.com/MicrosoftDocs/azure-docs/blob/f7b00714dc559976c34e092517f43fa29f577669/articles/service-bus-messaging/authenticate-application.md#L40-L42) than sending or receiving.
- **Tracing is not continued by default.** The outbox has to store the trace ID. The handler joined the publisher's trace only with the client's [experimental switch](https://github.com/Azure/azure-sdk-for-net/blob/4e4c19469fe598b9f28a73d065514106985e7560/sdk/core/Azure.Core/src/Shared/DiagnosticScope.cs#L460-L476).

### The message on the wire

By default both libraries send the event as plain JSON with a source-generated context, and put their own data in message properties. Wolverine writes the .NET type name as the subject, which can be [replaced by an alias](https://github.com/JasperFx/wolverine/blob/V7.2.0/src/Wolverine/WolverineOptions.cs) _(single source)_.

[CloudEvents](https://github.com/cloudevents/spec/blob/71ff3feb715c1b4fec8ef2b7e647ae1fa4b13089/cloudevents/bindings/amqp-protocol-binding.md) in binary mode keeps that body and adds application properties such as the event's type and source. Written by hand, it worked under native AOT with JSON reflection off.

- **Prefix.** The binding allows `cloudEvents_` and `cloudEvents:` and prefers the first. A subscription's SQL filter reads `cloudEvents_type` as it is, and the other only in brackets.
- **The official .NET SDK does not fit directly.** Its [AMQP package](https://github.com/cloudevents/sdk-csharp/blob/d9d0d7b4c60772ced97d1ae5fdd40ce3165c64c4/src/CloudNative.CloudEvents.Amqp/AmqpExtensions.cs) is written for another client library.

### What the document can say

AsyncAPI 3.1.0 does not mention Azure or Service Bus. The AMQP 1.0 binding, `amqp1`, [must be empty](https://github.com/asyncapi/bindings/blob/6faa002cf71e766e5072b3015fe9fbc2448a525a/amqp1/README.md) for servers, channels, operations and messages. LaunchPad would set its own convention:

| Service Bus                                         | AsyncAPI                                       | Note                                                                                                                                                                                                                                               |
| --------------------------------------------------- | ---------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Topic or queue                                      | A channel, with the entity's name as address   | Fits the [spec's definition](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#channelObject), so sender and receiver share an address                                                                                                 |
| Publishing                                          | A `send` operation                             |                                                                                                                                                                                                                                                    |
| Subscription                                        | An `x-` field on the `receive` operation       | No standard field. Solace and Kafka put [the equivalent](https://github.com/asyncapi/bindings/blob/6faa002cf71e766e5072b3015fe9fbc2448a525a/solace/README.md) on the operation. A channel of its own also validates, but then the addresses differ |
| Filter, sessions, duplicate detection, dead letters | `x-` fields                                    | `bindings.servicebus` is rejected by the official schema; an `x-` key inside `bindings` is accepted                                                                                                                                                |
| Protocol                                            | Free text, required                            | Of 21 published Service Bus documents found by search, 18 say `amqp` or `amqps`. One says `amqp1`, the name of the binding                                                                                                                         |
| CloudEvents properties                              | Message headers, or a trait shared by messages | No official trait: [the proposal](https://github.com/asyncapi/spec/pull/1161) was closed unmerged                                                                                                                                                  |
| Correlation ID                                      | An application property or a payload member    | The AMQP property itself [cannot be referred to](https://github.com/asyncapi/spec/blob/v3.1.0/spec/asyncapi.md#correlationIdObject)                                                                                                                |

The library shows through here. With Mocha the service reads a queue of Mocha's, so a document that names only the subscription is incomplete, and only some choices end in the broker's dead-letter queue.

**Which of Bielu's two seams.** Both wrote documents that pass the official 3.1.0 schema and AsyncAPI's parser. Only the document transformer could express everything in the table. The metadata provider alone has no `x-` fields on objects, no constant header values such as the event type, and no control over channel keys. It carried the subscription only with a custom binding or an operation transformer beside it.

**Dates are rewritten.** ByteBard [writes any string that looks like a date as a date and time](https://github.com/ByteBardOrg/AsyncAPI.NET/blob/f863e7a72355fc224c8932fbbeb677e8133bf83c/src/ByteBard.AsyncAPI/Writers/AsyncApiWriterAnyExtensions.cs#L140-L154), in the build machine's time zone if it has none: `x-deprecation-date: "2027-01-01"` came out differently in UTC and in Tokyo. A small extension type that writes the raw string avoids it. Examples in a payload have the same problem, with no tested answer _(single source)_.

**In Scalar**, `x-` fields are hidden until `ShowExtensions` names them.

### The document of a worker

An application that only handles events may have no HTTP endpoints. Two ways gave its document, and both need the ASP.NET Core shared framework, which Bielu brings _(single source)_:

- **At build time**, with `Microsoft.Extensions.ApiDescription.Server`, as for OpenAPI. The build [starts the application's hosted services](https://github.com/dotnet/aspnetcore/blob/eaa350d1b3433cb72cdc1c80529274914e73374e/src/Tools/GetDocumentInsider/src/Commands/GetDocumentCommandWorker.cs), so a receiver starts too, and one that throws fails the build. Receivers and outbox senders have to be left out, including those Wolverine or Mocha would start.
- **With a command-line switch** that builds the host, writes the document and exits. It started nothing and also worked as a native binary, with trimming and AOT warnings from ByteBard and Bielu.

### Testing

Microsoft's emulator runs on arm64 and x64 and was good enough to test sessions, duplicate detection, dead-lettering and filters.

- It needs SQL Server, whose image is x64 only (2.2 GB). On an Apple computer it ran under emulation.
- Its [limits](https://github.com/MicrosoftDocs/azure-docs/blob/f7b00714dc559976c34e092517f43fa29f577669/articles/service-bus-messaging/overview-emulator.md) include 10 connections, 50 queues and topics, no Entra ID and nothing kept after a restart. Microsoft intends it for sequential tests.
- It crashed at startup on arm64 when its configuration file held subscription rules. Creating them with the administration client worked _(single source)_.
- Aspire 17.0.2, the version of LaunchPad's [sample AppHost](../../sample/Directory.Packages.props#L9), [starts it with its SQL Server](https://github.com/microsoft/aspire/blob/v17.0.2/src/Aspire.Hosting.Azure.ServiceBus/AzureServiceBusExtensions.cs#L370-L520) _(single source)_.

## 10. Not verified

- Bielu inside LaunchPad under native AOT. In `Sample.Minimal`, with its joints and `SystemJsonTextJoint`, it ran under JIT only.
- Native AOT on linux-x64, or with replies, message and operation bindings, security schemes or YAML.
- Which AsyncAPI versions the client generators accept, which decides the version to write.
- Whether Scalar 3.6.0 shows the item schema of a server-sent events response.
- Whether controller actions that answer with server-sent events are described as Minimal API endpoints are.
- A native AOT publish of Bielu's Wolverine package.
- Anything against a real Azure Service Bus namespace: throttling, managed identity, large messages, partitioned entities, throughput.
- The Service Bus client, an EF Core outbox or the emulator on linux-x64, including LaunchPad's CI.
- An EF Core outbox under native AOT on SQL Server with date columns, and Wolverine's or Mocha's outbox on any database but PostgreSQL.
- A receiver with the EF Core inbox under native AOT.
- The inbox and the lease-based outbox on Azure SQL, whose optimized locking may change the stall when sent rows are deleted, and why SQL Server waits there at all.
- The request written before compilation, by an MSBuild task or by the pre-compilation output, in Visual Studio or Rider, and the task under the .NET Framework MSBuild of Visual Studio.
- `dotnet format` on the request file with the warning header.
- Long editing sessions with the pre-compilation output, where [Roslyn issue 86062](https://github.com/dotnet/roslyn/issues/86062) could show.
- The Keryx change for generic requests against Keryx's benchmarks.
- The order of `AppDomain.GetAssemblies()`, on which the module initializer of [section 5](#registering-asyncapi-first) rests.
- Bielu's own command-line tool, and the ordering of LaunchPad's joints under native AOT: `Sample.Minimal` does not publish with native AOT.
- Several application instances sending from one Wolverine or Mocha outbox, and sessions with either.
- LaunchPad's generated Wolverine setup in an application that already uses Wolverine.
- Who uses Mocha in production.

## 11. Open decisions

Some of these already have an answer recorded in the design session this research belongs to. Those answers are repeated here to be confirmed against the findings, not as conclusions of the research.

| Question                                            | Recorded answer                                                                                                 | What the research adds                                                                                                                                                    |
| --------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| What does the document describe?                    | Events LaunchPad declares and generates                                                                         | Fits: nothing can be inferred, and nothing exists to describe yet                                                                                                         |
| Existing streams in AsyncAPI too?                   | No, OpenAPI only                                                                                                | Fits: OpenAPI 3.2 describes them                                                                                                                                          |
| What is an event in code?                           | A plain type in a contracts assembly, with no reference to Keryx; not a Keryx notification                      | Fits: a plain type can be shared without a reference to Keryx. It needs a place in the JSON context manifest                                                              |
| How does an application declare its events?         | On an event host, a partial class for each transport that lists them one by one (`[Sends<T>]`, `[Receives<T>]`) | Fits: Keryx cannot say what an application sends, nor that a received event lacks a handler                                                                               |
| What comes from that declaration?                   | Both the delivery code and the AsyncAPI document                                                                | The Keryx request of a received event cannot come from a source generator's ordinary output. It can be written before compilation ([section 9](#writing-the-request))     |
| What does the event host list for a received event? | The event, not its request                                                                                      | Keryx's own diagnostics then miss a received event without a handler, so LaunchPad has to report it                                                                       |
| Who writes the Keryx request of a received event?   | LaunchPad, not the application                                                                                  | An MSBuild task or Roslyn's pre-compilation output worked, each with costs; a change to Keryx would remove the request for each event ([section 9](#writing-the-request)) |
| Who writes the document?                            | Bielu, behind a model of LaunchPad's own                                                                        | Works. The OpenAPI conflict, the AOT warnings and the rewritten dates come with it                                                                                        |
| Which directions?                                   | Send and receive                                                                                                | Service Bus does both. Server-sent events only send                                                                                                                       |
| In what order?                                      | Broker first, with Azure Service Bus                                                                            | Brokers fit AsyncAPI best, though Service Bus has no binding. Server-sent events are already in OpenAPI                                                                   |
| Which library talks to Service Bus?                 | LaunchPad's own code, on the Azure client                                                                       | Receiving and sending ran under native AOT without warnings. LaunchPad owns the edge cases of [receiving](#receiving) and the client's retry options                      |
| How is an event published?                          | Through a transactional outbox on EF Core, from the start, owned by LaunchPad                                   | A lease-based outbox worked on PostgreSQL and SQL Server after three changes ([section 9](#the-outbox))                                                                   |
| Which databases?                                    | PostgreSQL and SQL Server, on EF Core 11                                                                        | The same LINQ served both, except the inbox's insert and SQL Server's read of the outbox, which are better written for each database                                      |
| Is native AOT promised?                             | For receiving and the transport, not for the outbox                                                             | The inbox also runs on EF Core, so a receiver that uses it meets EF Core's limits (not run)                                                                               |
| How is a received event handled?                    | By exactly one handler, through Keryx 0.2.2, so that behaviors run                                              | Works with a request for each event. Keryx checks the handler of each request, not of each event                                                                          |
| Is there an inbox?                                  | Yes, LaunchPad's own, on EF Core                                                                                | It handled each event once, for what the handler writes in the inbox's transaction ([section 9](#the-inbox))                                                              |
| Topics                                              | One topic for each event                                                                                        | Each event is then one channel in the document                                                                                                                            |
| Is order promised?                                  | No                                                                                                              | The lease-based outbox kept order except past a failed row; nothing relies on it                                                                                          |
| The message on the wire?                            | CloudEvents                                                                                                     | Binary mode, written by hand, worked under native AOT with JSON reflection off                                                                                            |
| Audiences and versions?                             | As for operations, `Internal` by default                                                                        | Works with Bielu's named documents. ADR-0018 covers operations on HTTP hosts only, so it would have to be amended                                                         |
| Who reads it?                                       | People in Scalar, client generators, pipelines                                                                  | Pipelines need build-time files, which is where the OpenAPI conflict is. No guild tool generates clients from AsyncAPI                                                    |
| Which release?                                      | 2.0                                                                                                             | It would put a fast-moving dependency into the release                                                                                                                    |

Still open, for Azure Service Bus:

1. **How LaunchPad writes the request:** an MSBuild task before compilation, Roslyn's pre-compilation output, or a change to Keryx so that one generic request serves every event? Is an editor that shows an error for a new handler until the next build acceptable?
2. **How a handler is found** for a received event, and how two events with the same short name map to handler classes.
3. **Does that request have a response?** Without one, a failure is an exception. With a union, it is a case, and the existing idempotency behavior applies.
4. **How the event is validated:** through `[Validate]` and `[ValidateNested]` on the request, or by a validator of LaunchPad's own for every received request?
5. **Which `DbContext`** holds the inbox and the outbox when an application has several: named on the event host, a publisher for each context, or a method on the context?
6. **How the tables reach the migrations:** a call in `OnModelCreating`, with an analyzer for a missing one, or a joint, which a design-time factory bypasses?
7. **SQL for each database** for the inbox's insert and SQL Server's read of the outbox, or portable SQL with EF Core's error logs filtered?
8. **The inbox's retention and cleanup:** who chooses how long IDs are kept, who deletes them, and where the inbox runs among behaviors relative to idempotency.
9. **What happens to a failed event:** how long between deliveries, and is it dead-lettered at once when it can never succeed?
10. **Who creates topics and subscriptions:** infrastructure code, or LaunchPad at startup with more rights?
11. **CloudEvents in which mode,** binary or structured, and with which prefix?
12. **The document's convention for Service Bus:** the protocol value, the name and place of the `x-` fields, and whether filters, sessions and dead letters belong in it.
13. **How a worker's document is written:** at build time with receivers left out, with a command-line switch, or both?
14. **Samples and tests:** which of PostgreSQL and SQL Server they use, and does CI run them and the emulator?

Still open, for the document and the package:

15. **Which of Bielu's seams:** a metadata provider, or a document transformer?
16. **The OpenAPI conflict:** register AsyncAPI first with the two additions of [section 5](#registering-asyncapi-first), one of them a template written into the application, report upstream and wait, or give up the build-time files?
17. **The AOT warnings** of Bielu, and of EF Core: list the new origins as known, or declare the package not AOT compatible?
18. **A union as an event:** one message with a schema for each case, or one message per case?
19. **Where the viewer part goes:** in the Scalar package, which would then know about AsyncAPI, or in the new package?
20. **Does the LaunchPad SDK add the package** to every web application, as it does Scalar, or only when something in the project asks for it?
21. **Glossary:** what LaunchPad calls AsyncAPI's channel and operation.

Still open, for the transports that come later:

22. **The order of server-sent events and SignalR** after the broker.
23. **Server-sent events in two documents:** accept it, or leave the endpoint out of one? Which one?
24. **SignalR under native AOT:** generate the hub and a sender that avoids `Hub<T>`, or leave it unsupported?
25. **A SignalR message's payload:** the method's arguments, which are easier to read, or the protocol's envelope, which carries the correlation ID?
26. **Which `x-` names** to use for SignalR, server-sent events and deprecation dates. OpenAPI already has LaunchPad's `x-deprecation-date` and `x-sunset-date`.
