# ValidationNoticesExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/foundation/src/Validation.Blazor/ValidationNoticesExtensions.cs)

The warnings and information a [LaunchPadValidator](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md) found, for a component that shows them its own way: draw them again when `EditContext.OnValidationStateChanged` is raised.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public static class ValidationNoticesExtensions
{
    // ...
}
```

## Methods

- [GetValidationNotices(EditContext)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions/methods.md#getvalidationnotices-editcontext) : `IReadOnlyList<ValidationFailure>` `extension` -- The warnings and information of the whole form.
- [GetValidationNotices(EditContext, FieldIdentifier)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions/methods.md#getvalidationnotices-editcontext-fieldidentifier) : `IReadOnlyList<ValidationFailure>` `extension` -- The warnings and information of a field.
