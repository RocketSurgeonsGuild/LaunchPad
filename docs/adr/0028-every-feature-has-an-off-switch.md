# Every feature has an off switch, and using one that is off is an error

Each feature of LaunchPad is on, and a project turns one off with `LaunchPadEnable<Feature>=false`. The one switch leaves out the package the SDK would add, what the generators of the feature write and read, and the templates that are of no use without it. A project that uses a feature it turned off doesn't build: `LPAD7001`, or `LPAD2027` for domain primitives.

The features are ASP.NET Core, its MVC, gRPC, HotChocolate, OpenAPI, validation, authorization, events, events over Azure Service Bus, idempotency keys, copied and tracked members, JSON context manifests and domain primitives.

## Why

- **A generator nobody uses isn't free.** [ADR-0026](0026-the-generators-are-one-assembly-in-areas.md) keeps them in one assembly and says that an unused one costs little. In a project of 600 plain files all of them together take about 139 ms after an edit of a declaration in an editor, and validation about 50 of them, as it has to look at every method and attribute. The others take 20 ms or less each, as they share most of what they ask the compiler. With nearly everything off it is 24 ms.
- **There were switches already**, for the packages the SDK adds and for validation. Validation's was asked after the project had been read, so it saved little, and the others left the generators on.
- **A switch that only takes something away hides mistakes.** An attribute of a feature that is off does nothing. For a rule that says what is valid or an event host that should be mapped, that has to be said while the project is built.

## How it works

- **The build tells the generators with a preprocessor symbol**, `LAUNCHPAD_NO_VALIDATION` for `LaunchPadEnableValidation=false`. Roslyn gives a generator the MSBuild properties only after it has read the declarations of the project. A file has the symbols it was parsed with, so a generator asks before it reads anything. A target sets them (`Rocket.Surgery.LaunchPad.Features.targets`), when every file that can set a property has been read.
- **A feature for another library follows that library.** The generators for ASP.NET Core, MVC, gRPC, HotChocolate, OpenAPI, access rules and idempotency keys (Keryx) are on where the library is among the project's references, however it got there: the project's own package, one the SDK added, or one that comes through another package or project. Elsewhere the build sets `LAUNCHPAD_WITHOUT_GRPC` and they read nothing. They write code against that library, so they would have written nothing there anyway. It isn't an error to use such a feature without its library beyond what is reported already (LPAD1017 for a host). Validation, events, members and JSON context manifests need Foundation only, so they are on in every project.
- **What the SDK turned off by itself doesn't count.** It adds no MVC to a native AOT application and no ASP.NET Core package to a Razor class library. That is about packages: the generators stay on.
- **The error looks at the project, and in an application at its libraries.** A library was compiled with its own switches, so only what the application has to add is looked for: operation and event hosts, and requests with a validator or an idempotency key, which the mediator of the application checks.
- **Turning authorization off opens nothing.** The switch leaves out the packages that say who is calling and what makes a refusal's case. The check in the mediator is in the package the project references, and a host still enforces the rules of its requests. So does the analyzer of access rules, which stays on.
- **OpenAPI has no error**, as it only describes what is there. LPAD1061 is about a library that forgot it.

## Consequences

- `LaunchPadEnableGrpc`, `LaunchPadEnableHotChocolate`, `LaunchPadEnableAspNetCore`, `LaunchPadEnableAspNetCoreMvc`, `LaunchPadEnableAuthorization` and `LaunchPadEnableEventsAzureServiceBus`, which only kept a package out, now turn the generators off too. A project that set one and uses the feature gets the error and removes the setting, or references the packages it wants itself.
- A new feature gets a switch: a member of `Feature` (`foundation/src/Shared/Generation/Features.cs`), a line in the targets, the assemblies it is for where it needs any, the question in its generators, and in `FeatureUses` what uses it. `FeatureTests` fails for a generator without one.
- With `LaunchPadEnableJsonContexts=false` the enum converters aren't written either, so an enum is in JSON what System.Text.Json makes of it by itself.

## Considered options

- **A feature is off until a project turns it on.** Every application would have to list what it uses, for a saving most can't notice.
- **Switches for the expensive generators only.** Simpler, and nobody could say which features have one.
- **Only follow the references, without a switch.** An application that gets a library through another one could not say that it doesn't want the feature, and validation, which costs the most, has no library to follow.
- **A warning.** What a generator left out is missing at run time, so it can't be left to be read.
