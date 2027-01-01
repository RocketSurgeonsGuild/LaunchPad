# ValidatedField

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.750`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/foundation/src/Foundation/Validation/ValidatedFields.cs)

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

- [Path](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedfield/properties.md#path) : `string` `get` -- Where the field is, seen from the whole value: `Stages[0].Thrust`.

## Methods

- [Contains(string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedfield/methods.md#contains-string) : `bool` -- Whether a path is the field's, or leads to something in it.
- [TryValidate(ValidationLimits, ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedfield/methods.md#tryvalidate-validationlimits-validationresult) : `bool` -- Validates the field, if none of its rules waits.
- [ValidateAsync(ValidationLimits, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedfield/methods.md#validateasync-validationlimits-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates the field.
