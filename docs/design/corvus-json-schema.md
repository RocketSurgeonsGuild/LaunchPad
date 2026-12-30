# Corvus.JsonSchema: where LaunchPad could use it

Status: **analysis, 2026-12-28**, with what was [decided](#decisions) that day at the end. LaunchPad was read at `2e850aa801`, the AsyncAPI branch ([#3535](https://github.com/RocketSurgeonsGuild/LaunchPad/pull/3535)) and the Service Bus branch ([#3537](https://github.com/RocketSurgeonsGuild/LaunchPad/pull/3537)) as pushed that day, and [Corvus.JsonSchema](https://github.com/corvus-dotnet/Corvus.JsonSchema) at version 5.8.19 (commit `8df6242534`).

## Recommendation

**Use Corvus to check JSON in the tests. Don't use the types it generates in LaunchPad's packages or in what LaunchPad generates.**

- **Its validator is a good fit for the tests.** It checked LaunchPad's AsyncAPI documents against the official 3.1 schema with the same answers as JsonSchema.Net, is Apache-2.0, and ends the hold on JsonSchema.Net 8. It can also check the OpenAPI documents, which nothing checks against the official schema today.
- **Its types don't fit LaunchPad.** A Corvus type is a view over a JSON document, not a plain type. In a System.Text.Json context, which is how LaunchPad reads and writes everything, it is **written as `{}` without an error**.
- **Generating event types from a sender's document is still worth having**, but as plain records and unions. Corvus doesn't write those, and its maintainer has [parked the idea](https://github.com/corvus-dotnet/Corvus.JsonSchema/issues/921).

## Uses

| Use                                           | Verdict             | Why                                                                                                                                                      |
| --------------------------------------------- | ------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| [AsyncAPI documents in tests](#tests)         | **Adopt**           | Same answers as JsonSchema.Net, stricter by default, and no version hold                                                                                 |
| [OpenAPI documents in tests](#tests)          | **Adopt**           | New coverage: a sample's 3.2 document passes the official schema, and a broken one fails                                                                 |
| [Published rules against validators](#rules)  | **Trial**, in tests | It found a real difference: `[Phone]` accepted digits its published pattern rejects, now fixed                                                           |
| [Event types for a receiver](#events)         | **No**              | The types don't work with JSON contexts, LaunchPad's unions or its validators, and the AsyncAPI generator refuses LaunchPad's documents                  |
| [Corvus's Service Bus transport](#events)     | **No**              | [ADR-0020](../adr/0020-launchpad-carries-events-itself.md) and [ADR-0012](../adr/0012-keryx-is-the-mediator.md): LaunchPad carries events, through Keryx |
| [A Chirograph generator](#chirograph)         | **No**, for now     | It handles more of OpenAPI than Refitter, but writes 164,300 lines where Refitter writes 1,176                                                           |
| [JSON written by hand](#json-written-by-hand) | **No**              | Small code against System.Text.Json and OpenAPI types, which Corvus replaces with its own                                                                |
| [Validation at run time](#rules)              | **No**              | It overlaps with LaunchPad's validation and can do less                                                                                                  |
| [Domain primitives](#rules)                   | **No**              | Primitives has no dependencies by decision, and Corvus has no normalization, smart enums or strong IDs                                                   |
| [Configuration files](#configuration-files)   | **No**              | The ones with a schema name it already, and Optionary writes the `appsettings.json` one                                                                  |

## What Corvus is

- **Two engines.** V5 (`Corvus.Text.Json`) is the one to consider. V4 (`Corvus.Json.*`) is still maintained, and new projects are pointed to V5.
- **Packages and licences.** `Corvus.Text.Json` needs `Corvus.Regex.Ecma262` and NodaTime, and nothing else on .NET 10 and later. All are Apache-2.0. Parts are derived from .NET's own JSON code, which is MIT. The validator is `Corvus.Text.Json.Validator`, which needs only `Corvus.Text.Json`.
- **.NET 11 and C# 15.** The packages target `net10.0` and .NET Standard, and worked on .NET 11. The source generator is built against Roslyn 4.12. A `oneOf` or `anyOf` type is a C# union, and a `switch` over one compiled without a fallback.
- **Source generator or tool.** Both use the same engine.
    - The generator completes a `partial struct` that names a schema file, which must be an `AdditionalFiles` item. A JSON pointer can name a schema inside an AsyncAPI document.
    - The `corvusjson` tool writes files that can be committed or packed. OpenAPI and AsyncAPI generation exist only there. It is a 41 MB package and 268 MB on disk.
- **Generated types** are `readonly struct`s over pooled memory. Reading one after its document is disposed throws `ObjectDisposedException`; `Clone()` makes a copy that lasts. Values are read with casts, changes go through a builder, and equality compares the JSON.
- **Native AOT.** An application that generated types, read events and validated a document published without a warning. Under JIT the validator emits IL after 1,000 validations, which an option turns off. It doesn't read types by reflection.
- **Health.**
    - 57 stable 5.x releases on NuGet since 2026-05-14, several with breaking changes in a minor version.
    - One person wrote 651 of about 750 commits. endjin sponsors it.
    - The validation engine was replaced in 5.6 (September), and wrong answers have been fixed since: until 5.8.18, two days before this was written, `0.01` equalled `0.02`.
    - That is acceptable for tests. It is a lot of movement for a package that applications would get from LaunchPad.

## Tests

`eventing/test/Events.AsyncApi.Tests` checks its documents with JsonSchema.Net 8.0.5, held there because 9 has a EULA. In a copy of the branch, `AsyncApiSchema` was rewritten on `Corvus.Text.Json.Validator`, about as many lines as before:

- All 31 tests passed, including the three that expect a broken document to fail.
- 1,100 documents, each with one member removed or replaced, were checked by both libraries. 33 answers differed, all from a `format` (a URL or reference that isn't one), which Corvus checks by default and JsonSchema.Net only when asked. With that turned on, **none** differed.
- A failure is harder to read in neither: both list the `oneOf` branches that didn't match.

Pass `allowFileSystemAndHttpResolution: false`, or a `$ref` it can't find is fetched over the network.

The official OpenAPI 3.2 schema accepted `Sample.Minimal`'s document and rejected one with a misspelled member. It would be added to the tests as the AsyncAPI one was, with its licence. It checks the document but not the schemas inside it, which needs the OpenAPI dialect too (not tried).

**Since then** ([#3542](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3542)), the tests check every OpenAPI document of the samples and the functional servers. The dialect works too, so the schemas inside a document are checked as well.

## Rules

**At run time, Corvus's validation overlaps with LaunchPad's** and would be a second answer to the same question. LaunchPad's rules have codes, messages, severities, conditions and services, run on the application's types, and reach every transport ([ADR-0013](../adr/0013-launchpad-owns-validation.md)). A JSON Schema can say only part of that. LaunchPad's validation stays as it is.

**In tests it can check that LaunchPad publishes what it enforces.** A `pattern` in JSON Schema is a JavaScript (ECMA-262) expression, and LaunchPad copied the .NET one into the document unchanged. The two don't always agree:

| Pattern          | Value                        | LaunchPad (.NET)         | Published schema    |
| ---------------- | ---------------------------- | ------------------------ | ------------------- |
| `[Phone]`'s      | `+1` and Arabic-Indic digits | accepted, before the fix | rejected            |
| `^[a-z]+$`       | `abc` and a line feed        | accepted                 | rejected            |
| `(?i)^abc$`      | `ABC`                        | accepted                 | not a valid pattern |
| `^\p{IsGreek}+$` | `αβ`                         | accepted                 | rejected            |

The first was `PhoneNumber.TryCreate` in the primitives' behavior tests, and is fixed: `[Phone]` now takes the digits 0 to 9 only. It was the only published one of the `PrimitivePatterns` with a class that means something else in .NET, and all of them are valid ECMA-262. The other rows are expressions an application writes itself. Since [#3544](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3544) LaunchPad checks the second as the schema reads it, and leaves the last two out of the document with a warning. The trial is a test that sends the same values through a domain primitive or validator and through the schema LaunchPad publishes for it. `CsCheck`, already used there, can make the values.

## Events

The question was whether a receiver could generate its event types from a sender's AsyncAPI document instead of sharing a contracts project ([#3506](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3506)).

**What worked.** The source generator read `RocketLaunched`, the `MissionOutcome` union and the recursive `StageSeparated` from LaunchPad's own documents. The types read events captured from a running server-sent events host, and rejected a wrong one, naming each member. The same worked under native AOT.

**What doesn't fit:**

- **JSON contexts.** With `[JsonSerializable(typeof(RocketLaunched))]`, System.Text.Json wrote `{}` and read an empty value, with no error. One generator can't see what another writes ([ADR-0007](../adr/0007-no-json-reflection.md)), so LaunchPad's contexts would do the same. A converter of 10 lines fixed it, but the type's own schema is then `true`: a service that also sends the event would document nothing.
- **Unions.** LaunchPad finds a union's cases by its one-parameter constructors and reads it through `Value`. A Corvus union has neither.
- **Validators and the handler.** LaunchPad's generators see an empty struct, so an event can have no rules. A handler must not keep an event without cloning it.
- **Size.** Three event types are 19,583 generated lines.

**Corvus's AsyncAPI generator is further away:**

- It supports 2.6 and 3.0, and refuses LaunchPad's 3.1 documents: `Unsupported AsyncAPI version: 3.1.0`.
- Told to read one as 3.0, it wrote code that doesn't compile (68 errors), because it uses an operation's name as a class name and LaunchPad's have dots (`LaunchEvents.send.RocketLaunched`).
- A sender's document says `send`, so consumer mode writes no handlers for it.
- What it generates sits on its own transports and handlers, beside Keryx, the outbox and the inbox.

**What would fit** is a build step that writes plain records and C# unions from a sender's document before the compiler runs, as Chirograph does for HTTP clients. LaunchPad's generators, the JSON context, Keryx and validation then see ordinary types. NJsonSchema, which Refitter uses, wrote plain classes for the simple events but an **empty class for the union**, so LaunchPad would probably write its own for the schemas its documents contain. Nothing in #3501, #3506, #3509 or #3510 depends on this, and a shared contracts project keeps working.

One thing helps every reader of these documents, whatever generates the types: **name the cases of a union**. They have no name in the document today, so Corvus calls `Landed` and `Lost` `AnyOf0Entity` and `AnyOf1Entity`.

## Where the event generator belongs

The build step will live in LaunchPad for now. Should it be in Chirograph instead? **Not yet. Build it in LaunchPad so that it can move**, and look again when one of the signs below shows up.

|                                                     | In LaunchPad                                                     | In Chirograph                                                                                                                                                                      |
| --------------------------------------------------- | ---------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Finding the document                                | A file to start with; more has to be written                     | **Already there**: a file, a server project or a URL with a cache that can be committed, all incremental. Private to its OpenAPI targets                                           |
| Writing the code                                    | LaunchPad already writes C# in generators and in an MSBuild task | It [writes no code itself](https://github.com/RocketSurgeonsGuild/Chirograph/blob/main/plans/chirograph.md#positioning), and runs tools others publish. None writes what is needed |
| What it is for                                      | Events are LaunchPad's                                           | "Typed HTTP clients from OpenAPI documents": a second item, a second kind of document and nothing to register, so a change of its principles                                       |
| Knowing LaunchPad (`[Event]`, `[Validate]`, unions) | Changes with the code it matches, in one pull request            | Would have to know LaunchPad, which it doesn't today, and be released first                                                                                                        |
| Frameworks                                          | .NET 11 only, so C# unions are always there                      | .NET 10 too, where a union needs another shape                                                                                                                                     |
| Who can use it                                      | LaunchPad applications                                           | Any .NET project. LaunchPad's SDK already chains Chirograph, so LaunchPad applications too                                                                                         |

The strongest point for Chirograph is finding the document, and the strongest against it is that it would have to own a code generator.

To keep the move cheap:

- The generator takes a document, a namespace and an output folder, and depends on no LaunchPad package. What is LaunchPad's own (`[Event]`, `[Validate]`) is an option.
- It runs before the compiler, and its files go to `obj`, as Chirograph's do.
- The first version reads a file in the project. It doesn't copy Chirograph's handling of URLs and projects.

Signs that it should move, or that Chirograph should run it as a tool LaunchPad publishes, as it runs Kiota:

1. Receivers want the document from a URL or from the sender's project in the same build. Chirograph could also make that part public, for LaunchPad to use, without taking the generator.
2. Someone wants the types without LaunchPad.
3. Chirograph takes on generators of its own, or documents other than OpenAPI, for another reason.

A generated type takes a member's `pattern` from the document as it is. The pattern is ECMA-262, so the rule on the generated type must check it that way and not as an ordinary .NET expression.

## Chirograph

Chirograph runs Kiota or Refitter over an OpenAPI document. For `Sample.Minimal`'s 14 operations:

|                   | Refitter (today) | Corvus                                                             |
| ----------------- | ---------------- | ------------------------------------------------------------------ |
| Generated code    | 1,176 lines      | 164,300 lines in 353 files, a 2 MB assembly, 12 seconds to compile |
| Models            | plain types      | views over pooled memory; the response must be disposed            |
| Error responses   | exceptions       | a typed result for each status, `MatchResult`                      |
| Checks the schema | no               | yes, optional                                                      |

It compiled without warnings. It wasn't run against the server. Typed errors would suit LaunchPad's union responses, but the models have the same trouble with JSON contexts as events do.

If someone wants it, Chirograph would need a third `Generator` value, the tool's package and arguments, `Corvus.Text.Json.OpenApi.HttpTransport`, and a registration template that wraps an `HttpClient` in Corvus's transport and registers one client for each tag, where Chirograph expects one for each item. An application can run the tool itself today.

## JSON written by hand

| Code                                                                                                                                 | Why it stays                                                                                                                              |
| ------------------------------------------------------------------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------- |
| `ValidationJson`, `LaunchPadHealthCheckResponseWriter`                                                                               | One loop over a `Utf8JsonWriter`. Corvus has a writer of its own of the same name, and health check data needs the JSON options           |
| `IdempotencyEntry`, `IdempotentResponse`                                                                                             | Written through the application's JSON options. Corvus can write canonical JSON, but one application always writes a request the same way |
| `JsonText`, `EventDocumentTransformer` (AsyncAPI branch)                                                                             | They fill the object model of the library that writes the document ([ADR-0021](../adr/0021-bielu-writes-the-asyncapi-documents.md))       |
| `openapi/src/OpenApi`, `OpenApiEmit`                                                                                                 | They change Microsoft.OpenApi's document inside ASP.NET Core                                                                              |
| `foundation/src/Spatial`, `foundation/src/NodaTime`, `hotchocolate/src/StrawberryShake*`, `hotchocolate/src/Spatial.StrawberryShake` | Converters for types that already exist, NetTopologySuite's and NodaTime's                                                                |

## Configuration files

`renovate.json`, `biome.json`, `.oxfmtrc.json` and the launch settings name their schemas, and nothing in LaunchPad reads them into types. The build already writes `appsettings.schema.json` through Optionary. MSBuild settings aren't JSON. The one thing without a schema that could have one is LaunchPad's own `x-sse`, `x-signalr` and `x-servicebus` fields, and that can wait until someone outside LaunchPad reads them.

## What would change

If only the recommendation is followed:

- **Packages:** `Corvus.Text.Json.Validator` replaces `JsonSchema.Net` in `Directory.Packages.props`, for tests only. Its `<9.0.0` rule in `.github/renovate.json` goes, and Corvus joins the list of packages only tests use. Group its updates: it releases about twice a week.
- **Docs:** the line of `AGENTS.md` that names JsonSchema.Net.
- **Public API, SDK, ADRs:** nothing.

Using Corvus's types instead would mean changing ADR-0007 (contexts are the only way to JSON), ADR-0010 (how a union is recognized), ADR-0013 (one validation) and ADR-0019 (an event is a plain type), and shipping Corvus to every application that receives events.

**What must not change either way:**

- The wire formats: event JSON, the CloudEvents attributes, `ValidationJson`, the health report, problem details and stored idempotency entries.
- No JSON through reflection (ADR-0007), and native AOT without new warnings.
- An event is a plain type with no reference to a library.
- Primitives and Foundation don't depend on Corvus.

## Risks

- **Wrong answers from a young engine.** The tests that break a document on purpose guard against a validator that accepts everything. Keep them.
- **One maintainer.** For tests the way back is one file of about 40 lines.
- **A silent `{}`.** An application can still put a Corvus type on an event host itself. If anyone does, LaunchPad should report it.

## Evidence

Everything ran on macOS arm64 with the .NET SDK 11.0.101, in throwaway applications or a copy of the AsyncAPI branch, none of it kept. Times are single runs, not benchmarks.

| Claim                                                                                | How it was checked                                                                                                                                      |
| ------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Generation on .NET 11                                                                | Run. Source generator 5.8.19 on three schemas inside two of LaunchPad's documents                                                                       |
| Native AOT                                                                           | Run. No warnings, 8.2 MB; 16 ms to load the AsyncAPI 3.1 schema and validate twice                                                                      |
| AsyncAPI documents pass the official schema                                          | Run. The three documents the branch's tests make, and 1,100 broken or changed ones, against both libraries (0.7 s for Corvus, 3.7 s for JsonSchema.Net) |
| Reading a real event                                                                 | Run. Four events captured from the branch's server-sent events host                                                                                     |
| `{}`, the converter, `true`, the union                                               | Run, with System.Text.Json's generator alone, not through LaunchPad's own context                                                                       |
| Corvus's AsyncAPI generator                                                          | Run, as it is and with `--specVersion 3.0`. With the dots taken out of the names, it compiled                                                           |
| OpenAPI document and client                                                          | Run: validated and compiled. The client wasn't called                                                                                                   |
| Patterns                                                                             | Run. #3544 added the tests that send values through a whole published document                                                                          |
| Service Bus transport, LaunchPad's generators on a Corvus type, Chirograph's changes | Read only                                                                                                                                               |
| Corvus's speed claims                                                                | Not checked, and nothing here rests on them                                                                                                             |

## Decisions

Made on 2026-12-28:

1. Corvus replaces JsonSchema.Net in the tests, and checks the OpenAPI documents too, once #3535 is merged.
2. Receivers will be able to generate event types from a sender's document, after 2.0.
3. The generator is built in LaunchPad for now. [Where it belongs](#where-the-event-generator-belongs) says when to look at Chirograph again.
4. Where .NET and the published pattern disagree, the published one is right. `[Phone]` was changed to match.

## Tickets

S is about a day or less of review-sized work, M a few pull requests' worth, L more.

1. [#3541](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3541): check the AsyncAPI documents with Corvus instead of JsonSchema.Net (S). After #3535 is merged.
2. [#3542](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3542): check the OpenAPI documents against the official 3.2 schema (S), for the samples and the functional servers. After 1.
3. [#3543](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3543): name the cases of a union event in the AsyncAPI document (S). Before 2.0, as it changes published documents, and the generated types take their names from it.
4. [#3544](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3544): make an application's own patterns mean what LaunchPad publishes (M): the test above for primitives and validators, and either a diagnostic for an expression that means something else in ECMA-262 or a check that follows it. After 1.
5. [#3545](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3545): generate event types from a sender's AsyncAPI document (M to design, L to build). After 2.0, and after 3 and #3506.
