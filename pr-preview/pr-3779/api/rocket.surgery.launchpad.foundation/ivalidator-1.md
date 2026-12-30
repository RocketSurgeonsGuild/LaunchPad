# IValidator<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1707`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/foundation/src/Foundation/Validation/IValidator.cs)

Validates a `T`. The generator writes one for every type that has rules; it is what an application injects and calls.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidator<T>
{
    // ...
}
```

## Type Parameters

- `T` -- The type validated.

## Remarks

Validation is asynchronous, as a rule may wait ( `MustAsync`). The validator of a type none of whose rules waits answers at once, with a completed `Tasks.ValueTask`1`.

## Methods

- [ValidateAsync(T, CancellationToken)](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.foundation/ivalidator-1/methods.md#validateasync-t-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates a value.
