# IValidate<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1332`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.467185d771328819bd5d4fa02bf7612599b83795/src/Validation/IValidate.cs)
- Implements: [IValidateAsync<T>](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/ivalidateasync-1.md)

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

- [Validate(T)](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/ivalidate-1/methods.md#validate-t) : [ValidationResult](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/validationresult.md) `abstract` -- Validates a value.
