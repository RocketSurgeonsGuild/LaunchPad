# IValidateAsync<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1349`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.13067ed179975e0ecd902562eb03d727fc8284ff/src/Validation/IValidateAsync.cs)

Validates a `T`. The generator writes one for every type that has rules; it is what an application injects and calls.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidateAsync<T>
{
    // ...
}
```

## Type Parameters

- `T` -- The type validated.

## Remarks

Every validated type has one. A type whose rules are all synchronous has an `Validation.IValidate`1` as well.

## Methods

- [ValidateAsync(T, CancellationToken)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/ivalidateasync-1/methods.md#validateasync-t-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates a value.
