# LaunchPadValidator

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1653`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2c2f48de87432074434a9589b1f2c44f0fc87234/foundation/src/Validation.Blazor/LaunchPadValidator.cs)
- Inherits: `ComponentBase`
- Implements: `IDisposable`

Validates the model of the surrounding `Forms.EditForm` with the validator LaunchPad generated for it, and reports the failures through the form's `Forms.EditContext` so the validation summary and messages show them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Blazor;

public sealed class LaunchPadValidator
    : Microsoft.AspNetCore.Components.ComponentBase,
      System.IDisposable
{
    // ...
}
```

## Remarks

A field is validated when it changes, with the rules of that member alone ( `Validation.IValidateMembers`1`): at once when they are synchronous, and otherwise as an asynchronous field validation of the form ( `EditContext.RegisterAsyncFieldValidator`), so `EditContext.IsValidationPending` is `true` for the field until its rules have run, and a later change cancels an earlier one. The view model of a `[Mutable]` type is validated this way with the rules of the type it is of, without making one.

The whole model is validated when the form asks with `EditContext.ValidateAsync`, which a form's submit uses. `EditContext.Validate`, which is obsolete, can't wait: with this validator the form throws, as it does for any asynchronous validator.

The validator is found by the model's type among those the generated `Add...Validators` methods registered ( `Validation.ObjectValidators`), with no reflection. A model without one is an error. A failure is shown on the field its path names; warnings and information are shown as messages too.

## Constructors

- [LaunchPadValidator](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator/constructors.md#constructor)

## Methods

- [Dispose](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator/methods.md#dispose) -- Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
