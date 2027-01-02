# LaunchPad owns validation

LaunchPad has its own validation, in place of ZeroAlloc.Validation: the runtime (namespace `Rocket.Surgery.LaunchPad.Validation`) is part of `Rocket.Surgery.LaunchPad.Foundation`, and the source generator is in LaunchPad's one analyzer assembly ([ADR-0004](0004-one-generator-assembly.md)), which Foundation carries. It was first a package of its own with its own analyzer package; see "Amended" below. The design is in [`docs/design/validation.md`](../design/validation.md), and the work is tracked by [#3374](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3374).

The generator writes one validator per validated type at build time, and merges into it every rule the type has:

- rule attributes on its members: LaunchPad's own, one for each rule, and the `System.ComponentModel.DataAnnotations` attributes the generator knows, compiled to the same checks;
- **function validators**, `static void Validate(IValidationBuilder<T> v, ...dependencies)`, and **class validators**, partial classes that implement `IValidatorDefinition<T>` and take their dependencies in their constructor. Both are found by their shape, as Keryx finds handlers, and several for one type merge;
- the rules of the type's base classes and interfaces, and the rules `[InheritFrom<T>]` and `[Mutable<T>]` carry over from `T`.

A `Validate` body is a build-time language: it may only call the builder, the generator reads it and writes the checks, and it never runs. Nothing is interpreted at run time: no reflection, no expression trees, no rule objects.

Each generated validator exposes one static **rule method** per member and a **rule manifest** that describes them. That is how rules cross assemblies with no source to read: a type that inherits from another calls its rule methods with its own values, the application's registration composes the validators several assemblies wrote for one type, and the API generators read the manifest for the OpenAPI schema.

Validation is asynchronous. An application injects `IValidator<T>` and awaits `ValidateAsync`; there is no synchronous interface. A validator none of whose rules waits answers with a completed `ValueTask`, so it costs no more than a synchronous call.

## Why

ZeroAlloc.Validation declares rules with attributes only, so a rule that needs code (one that reads two members, applies under a condition or asks a service) has nowhere to go but a `[Must]` method. Its generator can't see what LaunchPad's `[Mutable]` and `[InheritFrom]` generators write, so the types they complete go unvalidated or are validated by delegation. And LaunchPad controls neither what it emits (the failure type, the paths, the codes, the registration) nor its vocabulary, which is not the one OpenAPI, Blazor and EF Core tooling already read.

## Considered Options

- **Keep ZeroAlloc.Validation and add function validators beside it.** Rejected: two validators per type with two failure types, and the composition with `[Mutable]` and `[InheritFrom]` stays unsolved.
- **[ValiCraft](https://github.com/hquinn/ValiCraft)** (MIT), whose generator rewrites a fluent `DefineRules` method the way this one rewrites `Validate`. Rejected as a dependency for the same reason as ZeroAlloc.Validation: its generator knows nothing of attributes, of LaunchPad's generators or of rules that cross assemblies. Its approach is the model for the function validators.
- **FluentValidation.** Rejected: it builds expression trees and compiles them at run time, which is what LaunchPad 2.0 left behind.
- **A `Validate` body that runs**, over a builder that takes values instead of lambdas. Rejected: the rules would not be known at build time, so they could not be carried over to another type, described to OpenAPI or split by member for a Blazor field.
- **A package of its own, `Rocket.Surgery.LaunchPad.Validation`, with its own analyzer package**, usable without the rest of LaunchPad. This is what was first built, and it was reversed (see "Amended"): the generator needs the `[Mutable]` and `[InheritFrom]` models of LaunchPad's analyzer, which had to be shared as linked source between two analyzer assemblies.
- **Integrations as templates**, as Primitives ships its Joints. Rejected: the gRPC interceptor, the HotChocolate error filter and the Blazor component are more than wiring. They stay integration packages ([ADR-0002](0002-package-per-integration.md)), renamed from `Rocket.Surgery.LaunchPad.ZeroAlloc.*` to `Rocket.Surgery.LaunchPad.Validation.*`.

## Consequences

Replacing ZeroAlloc.Validation is a breaking change for every application that validates: the attributes move to `Rocket.Surgery.LaunchPad.Validation.Rules`, the injected type becomes `IValidator<T>`, whose only method is asynchronous, and the failures have LaunchPad's shape (path, code, message, severity and the values of the message's placeholders). The rule attributes share names with `System.ComponentModel.DataAnnotations` (`[MaxLength]`, `[EmailAddress]`), so a file imports one namespace or the other, or aliases one.

LaunchPad now maintains a validation library: every built-in rule, its message, and a diagnostic for everything the generator refuses to read. A type that holds a `Validate` function, and every class validator, must be `partial`, because the generated validator is written inside it to reach its private members and dependencies. The generated rule methods are public members of every library that validates, hidden from IntelliSense: changing a library's rules changes what the assemblies that inherit them call.

## Amended

Amended 2026-12-04: validation is folded into Foundation. The runtime types moved from `src/Validation` to `foundation/src/Foundation/Validation` (their namespace is unchanged), the generator, analyzers and code fixes moved from `src/Validation.Analyzers` to `foundation/src/Analyzers/Validation`, and the `Rocket.Surgery.LaunchPad.Validation` and `Rocket.Surgery.LaunchPad.Validation.Analyzers` packages are gone. The integration packages (`Rocket.Surgery.LaunchPad.Validation.*`) depend on Foundation.

What follows from it:

- Every project that references Foundation runs the validator generator. A project turns it off with `LaunchPadEnableValidation=false`; it also does nothing in a project that doesn't reference Foundation.
- A type opts in to attribute rules with `[Validate]`. The attributes of a type that doesn't say it, LaunchPad's and the `System.ComponentModel.DataAnnotations` ones alike, are not read, so the attributes of an Entity Framework entity or of a generated API client stay what they were written as. LPAD3002 warns about one of LaunchPad's rule attributes on a type that doesn't say `[Validate]`. A `Validate` function and a class validator need no marker.
- The LaunchPad SDK adds `Validation.Blazor` to a Blazor project, without the project asking, unless `LaunchPadEnableValidation` is `false`. (Until 2027-01-01 it added a `Validation.*` package for ASP.NET Core, gRPC and HotChocolate too; see below.)
- Validation is a step of the mediator ([ADR-0012](0012-keryx-is-the-mediator.md)): a request that has errors is answered with the `UnprocessableEntity` case of its response by Foundation's `LaunchPadValidatorBehavior` template. A stream, a request without a response and a notification instead throw `ValidationFailedException` when invalid ([ADR-0014](0014-a-stream-reports-a-failure-by-throwing.md)). The samples validate with LaunchPad's validation.
- ZeroAlloc.Validation is removed: nothing references it, the `Rocket.Surgery.LaunchPad.ZeroAlloc.*` packages and the SDK's detection of the library are gone, `[Mutable]` writes no validator of its own, and `LaunchPadHealthCheckOptions` is validated by the validator LaunchPad's analyzer writes for it.

Amended 2027-01-01: the transports answer a failed validation themselves. `Rocket.Surgery.LaunchPad.Validation.AspNetCore`, `Rocket.Surgery.LaunchPad.Validation.Grpc` and `Rocket.Surgery.LaunchPad.Validation.HotChocolate` are gone: `ValidationProblemDetailsJoint` and `ValidationFailedProblemDetails` are in `Rocket.Surgery.LaunchPad.AspNetCore`, `ValidationGrpcJoint` and its interceptor in `Rocket.Surgery.LaunchPad.Grpc`, and `ValidationHotChocolateJoint`, `ValidationErrorFilter` and `ValidationNoticesMiddleware` in `Rocket.Surgery.LaunchPad.HotChocolate`, each in the namespace of the package it is in now. Validation is part of Foundation, which all three reference, so a package of its own for each transport brought nothing an application could leave out, and an application that referenced a transport's package without the SDK got answers without the failures until it found the second package. `Rocket.Surgery.LaunchPad.Validation.Blazor` stays a package ([ADR-0002](0002-package-per-integration.md)): it brings the components, which no other LaunchPad package has. `LaunchPadEnableValidation=false` still turns the generator off and leaves `Validation.Blazor` out; the joints of the transports stay, and do nothing where nothing throws `ValidationFailedException`.
