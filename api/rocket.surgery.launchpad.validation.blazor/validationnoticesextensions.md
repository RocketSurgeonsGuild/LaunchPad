# ValidationNoticesExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-beta.750`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/foundation/src/Validation.Blazor/ValidationNoticesExtensions.cs)

The warnings and information a [LaunchPadValidator](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md) found, for a component that shows them its own way: draw them again when `EditContext.OnValidationStateChanged` is raised.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public static class ValidationNoticesExtensions
{
    // ...
}
```

## Methods

- [GetValidationNotices(EditContext)](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions/methods.md#getvalidationnotices-editcontext) : `IReadOnlyList<ValidationFailure>` `extension` -- The warnings and information of the whole form.
- [GetValidationNotices(EditContext, FieldIdentifier)](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions/methods.md#getvalidationnotices-editcontext-fieldidentifier) : `IReadOnlyList<ValidationFailure>` `extension` -- The warnings and information of a field.
