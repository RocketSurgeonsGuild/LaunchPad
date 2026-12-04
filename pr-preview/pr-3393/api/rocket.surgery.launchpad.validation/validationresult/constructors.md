# ValidationResult Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationResult](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/validationresult.md)
- Kind: `Constructors`
- Members: `1`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

<a id="constructor"></a>
<a id="constructor-immutablearray-validationfailure"></a>

## ValidationResult(ImmutableArray<ValidationFailure>)

- Name: `Constructor(ImmutableArray<ValidationFailure>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3393-merge.Sha.ba76dcd4f69892f3602c7c515d5e9ca740292721/src/Validation/ValidationResult.cs#L19-L32)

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
