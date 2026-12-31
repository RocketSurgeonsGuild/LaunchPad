# ValidationResult Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationResult](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Kind: `Constructors`
- Members: `1`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

<a id="constructor"></a>
<a id="constructor-immutablearray-validationfailure"></a>

## ValidationResult(ImmutableArray<ValidationFailure>)

- Name: `Constructor(ImmutableArray<ValidationFailure>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.cdd2f3dc58ad9b929a6cd8b84fecd14d7993708f/foundation/src/Foundation/Validation/ValidationResult.cs#L21-L34)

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
