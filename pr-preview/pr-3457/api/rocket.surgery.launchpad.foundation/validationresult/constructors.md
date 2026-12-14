# ValidationResult Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3457/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationResult](/LaunchPad/pr-preview/pr-3457/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Kind: `Constructors`
- Members: `1`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3457/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

<a id="constructor"></a>
<a id="constructor-immutablearray-validationfailure"></a>

## ValidationResult(ImmutableArray<ValidationFailure>)

- Name: `Constructor(ImmutableArray<ValidationFailure>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3457-merge.Sha.b0ae2896e5a857fde7e3e4482e090a32f0e40e3a/src/Foundation/Validation/ValidationResult.cs#L19-L32)

Creates a result from the failures found.

```csharp
public struct ValidationResult
{
    public ValidationResult(
        ImmutableArray<ValidationFailure> failures)
    {
        // ...
    }
}
```

## Parameters

- `failures` (`ImmutableArray<ValidationFailure>`)
  The failures.
