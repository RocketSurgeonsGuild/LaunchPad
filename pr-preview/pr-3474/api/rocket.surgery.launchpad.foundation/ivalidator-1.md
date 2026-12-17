# IValidator<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3474/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1394`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3474-merge.Sha.609c7180605ed3d906233c6327b1fb20168344f4/src/Foundation/Validation/IValidator.cs)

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

- [ValidateAsync(T, CancellationToken)](/LaunchPad/pr-preview/pr-3474/api/rocket.surgery.launchpad.foundation/ivalidator-1/methods.md#validateasync-t-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates a value.
