# IValidatorDefinition<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/foundation/src/Foundation/Validation/IValidatorDefinition.cs)

A class that declares rules for `T`. Its dependencies are its constructor's parameters, and its `IValidatorDefinition`1.Validate` is read by the generator at build time and never called: the rules it declares are written into the generated `Validation.IValidator`1` of `T`, with every other rule the type has.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidatorDefinition<T>
{
    // ...
}
```

## Type Parameters

- `T` -- The type the rules are for: a type to validate, or a base class or interface whose rules apply to everything under it.

## Remarks

The class must be `partial`. A function does the same with less: a `static` method named `Validate` whose first parameter is an `Validation.IValidationBuilder`1` and whose other parameters are its dependencies.

## Methods

- [Validate(IValidationBuilder<T>)](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.foundation/ivalidatordefinition-1/methods.md#validate-ivalidationbuilder-t) `abstract` -- Declares the rules. The body may only call the builder.
