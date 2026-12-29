# LaunchPad never serializes JSON through reflection

LaunchPad reads and writes JSON only with the JSON contexts it is given: the application's, registered explicitly with `AddJsonTypeInfoResolver`, and LaunchPad's own, chained behind them. The `JsonSerializerOptions` LaunchPad builds never get the reflection based resolver, so a type no JSON context knows fails the same way in a JIT application as in a native AOT one, and the gap shows up in development rather than after publishing. Enums are written as camel case strings by generic converters that a generator registers for the enums the JSON contexts reach, since the reflection based enum converter needs dynamic code.

An executable gets its JSON context written by its build: every library lists its JSON types in an assembly-level manifest, and an MSBuild task reads the manifests of the referenced assemblies and writes a `JsonSerializerContext`, with a Joint that registers it, as source before the compiler runs. It is written by MSBuild rather than by a generator because the System.Text.Json source generator never sees another generator's output, and it names types from referenced assemblies because their metadata includes the members LaunchPad's own generators (property tracking, `[InheritFrom]`) add to them.

## Considered Options

- **Keep the reflection resolver last in JIT applications.** Rejected: an application would work under JIT and fail only once published trimmed or AOT, when it is most expensive to find out.
- **Scan referenced assemblies for mediator requests at build time** instead of reading manifests. Rejected: the task would need every mediator library's rules; the generator that writes the manifest already has them, shared with the API generators.
- **Discover hand-written JSON contexts automatically** (Specular scanning or a generated Joint). Deferred: creating the contexts without reflection and coupling Specular to System.Text.Json cost more than one registration line.

## Consequences

ASP.NET Core's own HTTP and MVC JSON options keep the reflection resolver ASP.NET adds to a JIT application; LaunchPad chains its resolvers in front of it but does not remove it. An application that wants reflection in LaunchPad's options adds the resolver itself, and LaunchPad leaves it in place. An enum no JSON context reaches has no converter, so where reflection is available it is written as a number. The NodaTime and spatial packages, which do not reference Foundation, chain their own converter-backed resolvers. The JSON runtime and its build task ship in Foundation, and the JSON generators in LaunchPad's one analyzer assembly ([ADR 0004](0004-one-generator-assembly.md)).

## Amendment, 2026-11-17

LaunchPad now takes ASP.NET Core's reflection resolver out of the HTTP JSON options too: `SystemJsonTextJoint` removes the resolvers a new
`Microsoft.AspNetCore.Http.Json.JsonOptions` starts with, so Minimal APIs, problem details, OpenAPI and the generated endpoints fail on a
type no JSON context knows under JIT the way they would under native AOT. A reflection resolver the application adds itself stays. The MSBuild
property `LaunchPadAspNetCoreJsonReflection=true` (the `AppContext` switch `Rocket.Surgery.LaunchPad.AspNetCore.KeepJsonReflection`) keeps
ASP.NET Core's resolver. MVC's JSON options keep theirs: MVC doesn't support native AOT, and its formatters and model binding read types no
context declares. Likewise LPAD1030, which names the Minimal API body and response types no context declares, runs in every project rather
than only trimmed and native AOT ones; `LaunchPadApiRequireJsonContext=false` turns it off. LPAD1055 names the types of hand-written
controller actions: MVC serializes them through reflection, but the OpenAPI documents, written with the HTTP JSON options, can't describe
them without a context.

Uploads, streams and file results (`IFormFile`, `Stream`, `FileResult`) are never JSON, but the OpenAPI documents need metadata for them too.
LaunchPad supplies it from converters that only throw, last in the HTTP JSON options' chain, rather than from a JSON context, which would
describe the members of `Stream`.

## Amendment, 2026-12-28

LPAD1030 covers hand-written Minimal API endpoints too. Without the reflection resolver, a handler that returns or reads a type no context
declares fails while ASP.NET Core builds its endpoints, which it does for all of them together, so every endpoint of the application answers
500 and the message doesn't name the endpoint. The check only reports what the source shows: which parameters are the body depends on the
services the application registers, so a parameter that may be a service is left alone, since a warning about working code in every
application costs more than a missed one.

## Amendment, 2026-12-28: parameters

A route, query, header or form parameter is parsed, never read as JSON, but the OpenAPI documents need metadata for its type as well.
Metadata of an enum or a type of the application can't be made at run time without dynamic code, and it would describe a body of that type
too, which must still fail. So LaunchPad replaces the type instead: in the API explorer, a parameter of a type no context declares gets a
type LaunchPad has metadata for, which only the options the documents are written with can use, and a schema transformer describes what the
endpoint parses, with the names of an enum in C#. The one thing it can't describe is a form a Minimal API endpoint maps to an object, whose members
only a context knows; LPAD1030 reports it.
