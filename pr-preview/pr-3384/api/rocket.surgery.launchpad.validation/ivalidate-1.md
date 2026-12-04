# IValidate<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1338`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.0c34481475d5bb3056bf5de5af07bbb2b9aba4cd/src/Validation/IValidate.cs)
- Implements: [IValidateAsync<T>](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/ivalidateasync-1.md)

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

- [Validate(T)](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/ivalidate-1/methods.md#validate-t) : [ValidationResult](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/validationresult.md) `abstract` -- Validates a value.
