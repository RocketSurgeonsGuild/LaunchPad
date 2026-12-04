# IValidate<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/IValidate.cs)
- Implements: [IValidateAsync<T>](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ivalidateasync-1.md)

Validates a `T` synchronously. Only a type with no asynchronous rule has one: asking for the `Validation.IValidate`1` of a type that has an asynchronous rule is a build error.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidate<T>
    : Rocket.Surgery.LaunchPad.Validation.IValidateAsync<T>
{
    // ...
}
```

## Type Parameters

- `T` -- The type validated.

## Methods

- [Validate(T)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ivalidate-1/methods.md#validate-t) : [ValidationResult](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationresult.md) `abstract` -- Validates a value.
