# LaunchPad owns validation

`Rocket.Surgery.LaunchPad.Validation` is LaunchPad's own validation: a runtime package and a source generator in an analyzer package of its own (`Rocket.Surgery.LaunchPad.Validation.Analyzers`), in place of ZeroAlloc.Validation. It is optional and depends on no other LaunchPad package, as Primitives is ([ADR-0008](0008-primitives-is-an-independent-strong-types-package.md)); its analyzer package is the same exception to [ADR-0004](0004-one-generator-assembly.md). The design is in [`docs/design/validation.md`](../design/validation.md), and the work is tracked by [#3374](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3374).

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
- **The generator in LaunchPad's one analyzer assembly** ([ADR-0004](0004-one-generator-assembly.md)), where it could share the `[Mutable]` and `[InheritFrom]` models directly. Rejected: Validation would then need Foundation's analyzer, and it is meant to be usable without the rest of LaunchPad. The models are shared as linked source instead.
- **Integrations as templates**, as Primitives ships its Joints. Rejected: the gRPC interceptor, the HotChocolate error filter and the Blazor component are more than wiring. They stay integration packages ([ADR-0002](0002-package-per-integration.md)), renamed from `Rocket.Surgery.LaunchPad.ZeroAlloc.*` to `Rocket.Surgery.LaunchPad.Validation.*`.

## Consequences

Replacing ZeroAlloc.Validation is a breaking change for every application that validates: the attributes move to `Rocket.Surgery.LaunchPad.Validation.Rules`, the injected type becomes `IValidator<T>`, whose only method is asynchronous, and the failures have LaunchPad's shape (path, code, message, severity and the values of the message's placeholders). The rule attributes share names with `System.ComponentModel.DataAnnotations` (`[MaxLength]`, `[EmailAddress]`), so a file imports one namespace or the other, or aliases one.

LaunchPad now maintains a validation library: every built-in rule, its message, and a diagnostic for everything the generator refuses to read. A type that holds a `Validate` function, and every class validator, must be `partial`, because the generated validator is written inside it to reach its private members and dependencies. The generated rule methods are public members of every library that validates, hidden from IntelliSense: changing a library's rules changes what the assemblies that inherit them call.
