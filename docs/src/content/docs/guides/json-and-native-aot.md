---
title: JSON and native AOT
description: Give LaunchPad the System.Text.Json metadata of your types with a source generated context, so the application trims and publishes with native AOT.
---

LaunchPad reads and writes JSON only with the JSON contexts it is given, never through reflection, in a JIT
application as much as in a trimmed or native AOT one ([ADR 0007](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0007-no-json-reflection.md)).
Every type that crosses the wire needs metadata from a source generated `JsonSerializerContext`, and a missing one fails during development
rather than after publishing.

## The generated JSON context

An executable project (a console or worker app, or an ASP.NET Core one) that references Rocket.Surgery.LaunchPad.Foundation gets a JSON
context written for it before it compiles. Every library that references Foundation lists, in its assembly, the types of it that cross the
wire as JSON:

- every mediator request (a Keryx `IRequest<T>`, `IRequest` or `IStreamRequest<T>`), with its response or stream item type,
- every `IPropertyTracking<T>` patch type, with its target,
- every [event](../../concepts/events/): a type marked `[Event]`, and each type an event host of the library lists with `[Sends<T>]` or `[Receives<T>]`,
- every type marked `[IncludeInJsonContext]`.

The application's build reads those lists from its referenced assemblies and writes `LaunchPadJsonContext` (in the project's root
namespace), with a `[JsonSerializable]` for each type, and a Joint that chains it into the application's JSON options. Nothing needs
wiring.

The context is written as source, not by a generator, because generators can't see each other's output: the System.Text.Json source
generator would never see a context another generator wrote. And it names types from referenced assemblies, because their metadata is
complete. A type compiled in the same project as the context only has the members its source declares, not the ones other generators
add to it (property tracking, `[InheritFrom]`). So keep operations and events in a contracts or core project. Those declared in the
application itself are still reported by LPAD1030.

| Property                        | Default                                     | Meaning            |
| ------------------------------- | ------------------------------------------- | ------------------ |
| `LaunchPadGenerateJsonContext`  | `true` in executables, not in test projects | Write the context. |
| `LaunchPadJsonContextName`      | `LaunchPadJsonContext`                      | The class name.    |
| `LaunchPadJsonContextNamespace` | `$(RootNamespace)`                          | The namespace.     |

A project that sets no `RootNamespace` has its name for one. Where that isn't a namespace C# can read, the context is in the one the .NET
templates would write: `rocket_api` for `rocket-api` and `_2fast` for `2fast`. Dovetail takes the root namespace as it is, so give such a
project a `RootNamespace`, or say where Dovetail's files go with `DovetailImportNamespace` and `DovetailExportNamespace`.

## Chaining a context of your own

For types the generated context doesn't cover, declare a context and register it, in a [Joint](../../concepts/joints/) or in the host's services:

```csharp
[JsonSerializable(typeof(RocketModel))]
[JsonSerializable(typeof(CreateRocket.Request), TypeInfoPropertyName = "CreateRocketRequest")]
[JsonSerializable(typeof(CreateRocket.Response), TypeInfoPropertyName = "CreateRocketResponse")]
public partial class RocketsJsonContext : JsonSerializerContext;

services.AddJsonTypeInfoResolver(RocketsJsonContext.Default);
```

`SystemTextJsonJoint` (in `Rocket.Surgery.LaunchPad.Foundation`) builds the `TypeInfoResolverChain` of every `JsonSerializerOptions` the
service provider creates from the registered resolvers. `SystemJsonTextJoint` (in `Rocket.Surgery.LaunchPad.AspNetCore`) copies those
options into the ASP.NET Core HTTP JSON options, and `MvcSystemJsonTextJoint` (in `Rocket.Surgery.LaunchPad.AspNetCore.Mvc`) into MVC's, so a
context registered once reaches Minimal APIs, controllers, problem details and the generated API endpoints.

The chain, first to last:

1. The application's resolvers (`order` 0, the default), in the order they were added. A resolver added twice is chained once.
2. LaunchPad's own resolvers (`JsonTypeInfoResolverRegistration.LibraryOrder`): the primitive and `object` values LaunchPad writes
   (problem details properties, health check data) and the NodaTime and NetTopologySuite types,
   which resolve from the converters their packages add.

The first resolver that knows a type wins, so an application can take over any type LaunchPad resolves. LaunchPad adds no reflection based
resolver: a type no JSON context knows throws `NotSupportedException`. An application that wants reflection adds
`DefaultJsonTypeInfoResolver` to the chain itself, and LaunchPad leaves it there.

ASP.NET Core puts a reflection based resolver in the HTTP JSON options of a JIT application. `SystemJsonTextJoint` takes it out, so Minimal
APIs, problem details, OpenAPI and the generated endpoints fail on a type no JSON context knows during development, the way a native AOT
publish would. To keep it, set the MSBuild property `LaunchPadAspNetCoreJsonReflection` to `true` (or the `AppContext` switch
`SystemJsonTextJoint.KeepReflectionSwitch` before the host is built). MVC's JSON options keep the reflection resolver: MVC doesn't support
native AOT, and its model binding and formatters read types no context declares.

## Types written by a converter

A converter in `JsonSerializerOptions.Converters` handles a type, but a resolver still has to hand out its metadata when the type is
serialized at the root or as an `object`. `JsonConverterTypeInfoResolver` builds it from the converter, without reflection:

```csharp
services.AddJsonTypeInfoResolver(new JsonConverterTypeInfoResolver().AddNullable<RocketId>().Add<Trajectory>());
```

## Enums

Rocket.Surgery.LaunchPad.Foundation ships a generator that registers a camel case `JsonStringEnumConverter<TEnum>` for every enum a JSON
context of the project declares or reaches (through properties, collections and base types), and `SystemTextJsonJoint` adds those converters
to the options. Generic converters need no dynamic code, so enums are camel case strings in a native AOT application too. An enum no JSON
context reaches has no converter, and where reflection is available it is written as a number. An enum with a `[JsonConverter]` of its own
keeps it.

## The API generators

The generated Minimal API endpoints read and write through the HTTP JSON options. Generators can't see each other's output, so they can't
declare a context for you; **LPAD1030** names each body and response type, each form a Minimal API endpoint maps to an object, and each event an event host sends, that no context in the
project or its references declares, in every project, and its code fix adds them to the project's context (or creates one). Set `LaunchPadApiRequireJsonContext` to `false` to turn
the check off. See [API generators](../api-generators/#native-aot).

## Minimal API endpoints you write

An endpoint you map yourself reads and writes through the HTTP JSON options too, and ASP.NET Core builds every endpoint of an application
together. One handler whose type no context declares is enough to make **every** endpoint answer 500:

```text
System.NotSupportedException: JsonTypeInfo metadata for type 'Status' was not provided by TypeInfoResolver of type ...
```

**LPAD1030** names those types while you build, and its code fix adds them to the project's context:

```csharp
app.MapGet("/status", () => new Status("ok")); // LPAD1030: Sample.Status

[JsonSerializable(typeof(Status))]
internal sealed partial class StatusJsonContext : JsonSerializerContext;

builder.Services.AddJsonTypeInfoResolver(StatusJsonContext.Default);
```

What a missing type stops depends on when ASP.NET Core asks for it:

| The handler                                                                      | Without a context                            |
| -------------------------------------------------------------------------------- | -------------------------------------------- |
| Returns the type, alone or in `Task<T>` or `ValueTask<T>`, or takes it as a body | Every endpoint answers 500.                  |
| Returns a typed result: `Ok<T>`, `Results<...>`, `ServerSentEventsResult<T>`     | That endpoint and the OpenAPI document fail. |

The type has to be declared exactly: a context that declares `Status` doesn't have `Status[]` or `IAsyncEnumerable<Status>`, and one that
declares a struct `Reading` doesn't have `Reading?`. An anonymous or a private type can't be named in a context, so use a record.

The check reads `MapGet`, `MapPost`, `MapPut`, `MapPatch`, `MapDelete`, `MapMethods`, `Map` and `MapFallback`, on the application or a
group, with a lambda or a method, and takes a parameter for the body by ASP.NET Core's own rules. It says nothing where the source doesn't
tell, so these can still fail when the application runs:

- A handler in a variable of a delegate type.
- What is behind `IResult` (which `Results.Ok(...)` returns), `object` or `TypedResults.Json(...)`. Prefer the other `TypedResults`, which
  also describe the response in the OpenAPI document.
- A parameter without an attribute that may be a service: an interface, a class JSON couldn't create, or a type the project registers. A
  service that looks like data, a class with a property to set, is taken for the body when another project registers it; `[FromServices]`
  says what it is, and `[FromBody]` that a parameter is the body.
- The response of an endpoint that may have an endpoint filter, its own or its group's, since the filter may answer with something else. An
  OpenAPI document still describes what the handler returns, so the type is reported where the project serves one and leaves no endpoint
  out of it.
- A class or a collection a form is mapped to (`[FromForm] Upload upload`) in a project that serves no OpenAPI document, or leaves an endpoint
  out of it: only the document needs its type. The other [values of a route, a query string, headers or a form](#route-query-header-and-form-parameters)
  need no context.
- A project that adds a JSON resolver other than a context, and a host LaunchPad's Joints aren't applied to (`ConfigureDovetail()`). A
  project that creates both kinds of host is checked where the method or class of the endpoint calls `ConfigureDovetail()`.

A library that maps endpoints is told LPAD1030 for a type only the application's own context declares, since it can't see that context.
Declare the type in a context of the library, or say `[IncludeInJsonContext]` on it.

A returned `Stream` or `PipeReader` is reported as well: ASP.NET Core writes what a handler returns as JSON, and a stream can't be. Return
`TypedResults.Stream` or `TypedResults.File`. The metadata LaunchPad has of [files and streams](#files-and-uploads) only describes them.

`LaunchPadApiRequireJsonContext=false` turns the check off, and a project that keeps the reflection resolver
(`LaunchPadAspNetCoreJsonReflection=true`) doesn't get it.

## Controllers

MVC's own JSON options keep the reflection resolver, so an action of a hand-written controller answers without a JSON context. ASP.NET Core
writes the OpenAPI documents with the HTTP JSON options though, where LaunchPad takes that resolver out: one body or response type no context
declares, and the whole document that lists the action answers 500. **LPAD1055** names those types while you build, and LPAD1030's code fix
adds them to the project's context:

```csharp
[JsonSerializable(typeof(IEnumerable<WeatherForecast>))]
internal sealed partial class WeatherForecastJsonContext : JsonSerializerContext;

builder.Services.AddJsonTypeInfoResolver(WeatherForecastJsonContext.Default);
```

The generated JSON context can't declare them for you: the build writes it from the libraries an application references, before the
application itself, where controllers usually are, is compiled. A controller's types that come from such a library can say
`[IncludeInJsonContext]` there instead, but a collection of one (`IEnumerable<WeatherForecast>`) is a type of its own and needs its own entry.

The check reads what ASP.NET Core reads: the return type (inside `Task`, `ValueTask`, `ActionResult<T>` and typed results such as `Ok<T>`),
`[ProducesResponseType]`, `[Produces(typeof(T))]`, `[ProducesDefaultResponseType]`, `[ProducesErrorResponseType]` and the body parameter. It says
nothing where the source doesn't tell:

- An action that only returns `IActionResult` or `IResult`, without an attribute that names a type, has no type in the document.
- An action no document lists: one with `[ApiExplorerSettings(IgnoreApi = true)]`, or of a controller without `[ApiController]`.
- The [files and uploads](#files-and-uploads) and the [route, query, header and form parameters](#route-query-header-and-form-parameters)
  LaunchPad describes itself.
- A parameter without a binding attribute that may be a service: an interface, or a class JSON couldn't create. A service that looks like
  data, a class with a property to set, is taken for the body of a `POST`; `[FromServices]` says what it is.

`LaunchPadApiRequireJsonContext=false` turns this check off too, and a project that keeps the reflection resolver
(`LaunchPadAspNetCoreJsonReflection=true`) doesn't get it.

## Route, query, header and form parameters

A value of the route, the query string, a header or a form is never JSON either: the endpoint parses it. LaunchPad describes a parameter of a
type no JSON context declares by what the endpoint takes for it, in Minimal APIs and controllers alike, so these need no context:

| The parameter                                                                                                             | In the document                                                                                                                                                            |
| ------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| An enum                                                                                                                   | A string, with the names of its members in C#. A `[Flags]` enum takes several of them, so it is any string.                                                                |
| A number (`ushort`, `uint`, `ulong`, `Int128`, `Half` and the like)                                                       | A number, as `int` and `double` are. `Int128`, `UInt128`, `BigInteger` and `Half` are strings in a controller, and where no attribute says where the parameter comes from. |
| `Guid?`, `DateOnly?` and the other nullable values                                                                        | The value.                                                                                                                                                                 |
| A type with a `TryParse` method, an `IParsable<T>`, `Version`, `IPAddress`; in a controller, a type with a type converter | A string.                                                                                                                                                                  |
| An array, and in a controller `List<T>` and the usual collections                                                         | An array of the above. `byte[]` is base 64 in a controller, and an array of numbers in a Minimal API endpoint.                                                             |
| A dictionary in a controller                                                                                              | An object.                                                                                                                                                                 |
| The members of an `[AsParameters]` type, and of a class a controller reads from the query string or a form                | A parameter or a property each, as above.                                                                                                                                  |

```csharp
app.MapGet("/rockets", ([FromQuery] RocketState? state, [FromQuery] Guid[] ids) => ...);
```

ASP.NET Core parses an enum by the names in C#, not by those a JSON converter would write (`JsonStringEnumMemberName` has no effect), and a
Minimal API endpoint is strict about their case. It takes the number behind a name too, which the document doesn't say.

A type a JSON context declares is described by that context. For an enum ASP.NET Core still writes the names in C#, but the items of an array
of a declared enum have the names its converter writes, which the endpoint only takes where they are the names in C#.

A [domain primitive](../../concepts/domain-primitives/) is described with its rules where it is a parameter of the route, the query string or a header. In an array or
a form, the document only says that it is a string.

The descriptions are for the parameters only: a body or a response of the same type still needs a context.

## Files and uploads

An upload or a file is never JSON, but ASP.NET Core still asks the HTTP JSON options for its metadata to describe it in an OpenAPI document.
LaunchPad has that metadata, so an action or a Minimal API endpoint needs no JSON context for these types, and a document describes each as a
binary string:

- `IFormFile`, `IFormFileCollection` and an array, `List<IFormFile>` or one of the usual collection interfaces of `IFormFile`, in
  `multipart/form-data`. A form read as `IFormCollection` is an object.
- `Stream`, `MemoryStream`, `FileStream` and `PipeReader`.
- `FileResult` and the file results of MVC (`FileContentResult`, `FileStreamResult`, `PhysicalFileResult`, `VirtualFileResult`) and of
  Minimal APIs (`FileContentHttpResult`, `FileStreamHttpResult`, `PhysicalFileHttpResult`, `VirtualFileHttpResult`).

ASP.NET Core leaves a file result out of the document unless an attribute names it, and takes a returned `Stream` for JSON unless the action
says what it answers with:

```csharp
[HttpGet("{id}/patch")]
[ProducesResponseType<FileResult>(200, "image/png")]
public IActionResult GetPatch(Guid id) => File(patches.Open(id), "image/png");
```

LPAD1055 reports any other stream, result or collection of uploads: name one of the types above instead, such as `Stream` for a stream of your
own. A class or a collection a Minimal API endpoint binds a form to (`[FromForm] Upload upload`) is your own type, which only a JSON context
can say the members of, with or without a file in it. The endpoint works without one, but the document that describes it answers 500, and
**LPAD1030** names the type where the project serves one. No document lists an endpoint mapped with `Map` or `MapFallback`. MVC lists the members of such a class itself, so a controller needs no context.

The metadata is for the documents only. ASP.NET Core writes what a Minimal API handler returns as JSON, so a handler that returns a `Stream`
answers 500; return `TypedResults.Stream` or `TypedResults.File`.

## Package compatibility

What works under native AOT lives in its own packages. A package that sets `IsAotCompatible` has no trimming or native AOT warning in its
own code; where a dependency can't be AOT compatible, the part that needs it is in a separate package named for what it is, which references
the AOT compatible one. A package whose dependencies aren't usable under native AOT doesn't claim it.

| Package                                                                    | Native AOT | Notes                                                                                                                                                                                        |
| -------------------------------------------------------------------------- | ---------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Rocket.Surgery.LaunchPad.Foundation`                                      | yes        |                                                                                                                                                                                              |
| `Rocket.Surgery.LaunchPad.Primitives`                                      | yes        |                                                                                                                                                                                              |
| `Rocket.Surgery.LaunchPad.AspNetCore`                                      | yes        | Minimal APIs, problem details, the HTTP JSON options and Serilog request logging.                                                                                                            |
| `Rocket.Surgery.LaunchPad.OpenApi`                                         | yes        | The OpenAPI documents.                                                                                                                                                                       |
| `Rocket.Surgery.LaunchPad.AspNetCore.Mvc`                                  | **no**     | MVC Core with application parts, the MVC API explorer, MVC's JSON options and client error mapping, Serilog filters for actions and pages. ASP.NET Core doesn't support MVC with native AOT. |
| `Rocket.Surgery.LaunchPad.Grpc`                                            | yes        | ASP.NET Core gRPC supports native AOT. gRPC services generated code first from operation hosts use protobuf-net's runtime model, which doesn't.                                              |
| `Rocket.Surgery.LaunchPad.Authorization`                                   | yes        | Access rules of requests.                                                                                                                                                                    |
| `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`                        | yes        | Their caller in ASP.NET Core, and the refusal at an endpoint.                                                                                                                                |
| `Rocket.Surgery.LaunchPad.Events.AsyncApi`                                 | yes        | The library that writes the documents warns (below).                                                                                                                                         |
| `Rocket.Surgery.LaunchPad.Events`                                          | yes        |                                                                                                                                                                                              |
| `Rocket.Surgery.LaunchPad.Events.Producers`                                | yes        | The publisher, and the sender of an outbox.                                                                                                                                                  |
| `Rocket.Surgery.LaunchPad.Events.Consumers`                                | yes        | The request of a received event, and what a transport and an inbox implement for receiving.                                                                                                  |
| `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`               | yes        | The event hosts' endpoints.                                                                                                                                                                  |
| `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`                        | yes        | The event hosts' hubs over JSON. ASP.NET Core's MessagePack protocol for SignalR doesn't support native AOT.                                                                                 |
| `Rocket.Surgery.LaunchPad.Events.AzureServiceBus`                          | yes        | What sending and receiving over Azure Service Bus share.                                                                                                                                     |
| `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`                | yes        | Sending needs the outbox too, which isn't supported (below).                                                                                                                                 |
| `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`                | yes        | An event host that only receives works with `Inbox = false`.                                                                                                                                 |
| `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions` | **no**     | The Service Bus triggers: the Azure Functions worker doesn't support native AOT.                                                                                                             |
| `Rocket.Surgery.LaunchPad.Events.EntityFramework`                          | **no**     | What the outbox and the inbox share: Entity Framework Core doesn't support native AOT yet (below).                                                                                           |
| `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`                | **no**     | The outbox, for the same reason.                                                                                                                                                             |
| `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`                | **no**     | The inbox, for the same reason.                                                                                                                                                              |
| `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions`                 | **no**     | The timer that sends the outbox, which isn't supported (below).                                                                                                                              |
| `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions`                 | **no**     | The timer that cleans the inbox, for the same reason.                                                                                                                                        |
| `Rocket.Surgery.LaunchPad.StrawberryShake`                                 | yes        |                                                                                                                                                                                              |
| `Rocket.Surgery.LaunchPad.NodaTime`                                        | yes        | LaunchPad's own System.Text.Json converters for every NodaTime type; NodaTime.Serialization.SystemTextJson isn't AOT compatible yet.                                                         |
| `Rocket.Surgery.LaunchPad.Spatial`                                         | yes        | Geometries only: GeoJSON features aren't supported under native AOT (below).                                                                                                                 |
| `Rocket.Surgery.LaunchPad.HotChocolate`                                    | **no**     | Hot Chocolate's server isn't usable under native AOT yet (below).                                                                                                                            |
| `Rocket.Surgery.LaunchPad.Authorization.HotChocolate`                      | **no**     | The caller of access rules in GraphQL fields, for the same reason.                                                                                                                           |

`foundation/test/Api/Aot/Packages.Aot` roots the AOT compatible packages and publishes them with `PublishAot` on every pull request that changes them.
It fails on any warning except the dependency warnings `foundation/test/Api/Aot/Packages.Aot/dependency-warnings.txt` lists, which are the ones below.
`foundation/test/Api/Aot/Authorization.Aot` is a console application that checks that access rules hold under native AOT.
`foundation/test/Api/Aot/Api.Aot.Application` is an application wired by its Joints, whose OpenAPI and AsyncAPI documents have to be the same under
native AOT as under JIT.

### What isn't supported under native AOT

**MVC.** ASP.NET Core doesn't support controllers, Razor Pages or views with native AOT. Reference `Rocket.Surgery.LaunchPad.AspNetCore.Mvc`
only in an application that uses them; `Rocket.Surgery.LaunchPad.AspNetCore` alone gives Minimal APIs and problem details.

**Entity Framework Core.** Its support for native AOT is experimental: it needs every query compiled ahead of time, and builds no model from
the application's types at run time. LaunchPad's outbox and inbox are built on it, so an application with an event host over
Azure Service Bus can't be published with `PublishAot`, unless the host only receives and turns its
[inbox](../../concepts/events/#handled-once) off.

**Hot Chocolate.** Most Hot Chocolate packages declare `IsAotCompatible`, but `HotChocolate.Types` still produces trimming and AOT warnings,
`HotChocolate.Data` (filtering, sorting, projections) and `GreenDonut` declare nothing, and a native AOT server fails at startup unless
`HotChocolate.Types` is kept from trimming
([ChilliCream/graphql-platform#10566](https://github.com/ChilliCream/graphql-platform/issues/10566)). `Rocket.Surgery.LaunchPad.HotChocolate`
uses `HotChocolate.Data` to name nested filter and sort types, so it doesn't claim `IsAotCompatible`. Strong IDs need nothing from it:
the [Primitives HotChocolate Joint](../../concepts/domain-primitives/#in-openapi-graphql-ef-core-and-dapper) makes each one an `ID`
scalar (by default) from a registry written at build time.

**GeoJSON features.** `Rocket.Surgery.LaunchPad.Spatial` adds NetTopologySuite.IO.GeoJSON4STJ's converters. Its geometry converters are AOT
safe; its converters for `IFeature`, `FeatureCollection` and `IAttributesTable` serialize the id, the attributes and the geometry with
`JsonSerializer` by their runtime type, so a native AOT publish warns (IL2104, IL3053 for `NetTopologySuite.IO.GeoJSON4STJ`). Under native AOT
they only work for values a JSON context in the options knows, and anything else throws `NotSupportedException`. Serialize geometries, or a
type of your own that holds one, rather than features. No System.Text.Json GeoJSON library is AOT compatible today.

**AsyncAPI documents** work, but publishing an application with `Rocket.Surgery.LaunchPad.Events.AsyncApi`, which the LaunchPad SDK adds for the
package of an [event transport](../../concepts/integration-packages/#events), prints warnings (IL2104, IL3053) for
`Bielu.AspNetCore.AsyncApi`, `ByteBard.AsyncAPI` and `System.Reflection.DispatchProxy`. They are about attributes, comments and
settings those libraries read through reflection, which LaunchPad doesn't use. An application that turns warnings into errors has to leave
these two out (`WarningsNotAsErrors`), or the package (`LaunchPadEnableEventsAsyncApi=false`).

**Code first gRPC services.** The gRPC services LaunchPad generates from operation hosts serialize with protobuf-net's runtime model, which
reflects over contracts and emits IL, so they don't work under native AOT. `Rocket.Surgery.LaunchPad.Grpc` itself is AOT compatible.

The NodaTime converters are LaunchPad's own until NodaTime.Serialization.SystemTextJson supports native AOT
([nodatime/nodatime.serialization#121](https://github.com/nodatime/nodatime.serialization/issues/121)): its `Interval` and `DateInterval`
converters look up the `Instant` and `LocalDate` converters with `JsonSerializerOptions.GetConverter(Type)`, which requires unreferenced and
dynamic code. LaunchPad's write the same JSON.
