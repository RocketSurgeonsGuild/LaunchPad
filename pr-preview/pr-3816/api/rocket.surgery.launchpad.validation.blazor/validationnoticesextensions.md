# ValidationNoticesExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3816-merge.Sha.a495d1c17580ed2c3822ea7e76e2e343c0d0ee47/foundation/src/Validation.Blazor/ValidationNoticesExtensions.cs)

The warnings and information a [LaunchPadValidator](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md) found, for a component that shows them its own way: draw them again when `EditContext.OnValidationStateChanged` is raised.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public static class ValidationNoticesExtensions
{
    // ...
}
```

## Methods

- [GetValidationNotices(EditContext)](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions/methods.md#getvalidationnotices-editcontext) : `IReadOnlyList<ValidationFailure>` `extension` -- The warnings and information of the whole form.
- [GetValidationNotices(EditContext, FieldIdentifier)](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions/methods.md#getvalidationnotices-editcontext-fieldidentifier) : `IReadOnlyList<ValidationFailure>` `extension` -- The warnings and information of a field.
