# ValidatedField

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1758`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/foundation/src/Foundation/Validation/ValidatedFields.cs)

One field of a value, or of an object in it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidatedField
{
    // ...
}
```

## Properties

- [Path](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation/validatedfield/properties.md#path) : `string` `get` -- Where the field is, seen from the whole value: `Stages[0].Thrust`.

## Methods

- [Contains(string)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation/validatedfield/methods.md#contains-string) : `bool` -- Whether a path is the field's, or leads to something in it.
- [TryValidate(ValidationLimits, ValidationResult)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation/validatedfield/methods.md#tryvalidate-validationlimits-validationresult) : `bool` -- Validates the field, if none of its rules waits.
- [ValidateAsync(ValidationLimits, CancellationToken)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation/validatedfield/methods.md#validateasync-validationlimits-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates the field.
