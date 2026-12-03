# IValidateAsync<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Type: [IValidateAsync<T>](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/ivalidateasync-1.md)
- Kind: `Methods`
- Members: `1`

Validates a `T`. The generator writes one for every type that has rules; it is what an application injects and calls.

<a id="validateasync"></a>
<a id="validateasync-t-cancellationtoken"></a>

## ValidateAsync(T, CancellationToken)

- Name: `ValidateAsync(T, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ValidationResult>`

Validates a value.

```csharp
public interface IValidateAsync<T>
{
    public abstract ValueTask<ValidationResult> ValidateAsync(
        T value,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
  The value.
- `cancellationToken` (`CancellationToken`) `optional`
  A token that cancels the rules that wait.

## Returns

`ValueTask<ValidationResult>` -- The rules the value did not meet.
