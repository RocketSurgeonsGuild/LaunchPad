# LaunchPadValidator

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Validation.Blazor/LaunchPadValidator.cs)
- Inherits: `ComponentBase`
- Implements: `IDisposable`

Validates the model of the surrounding `Forms.EditForm` with the validator LaunchPad generated for it, and reports the failures through the form's `Forms.EditContext` so the validation summary and messages show them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public sealed class LaunchPadValidator
    : Microsoft.AspNetCore.Components.ComponentBase,
      System.IDisposable
{
    // ...
}
```

## Remarks

A field is validated when it changes, with the rules of that member alone ( `Validation.IValidateMembers`1`): at once when they are synchronous, and otherwise as an asynchronous field validation of the form ( `EditContext.RegisterAsyncFieldValidator`), so `EditContext.IsValidationPending` is `true` for the field until its rules have run, and a later change cancels an earlier one. The view model of a `[Mutable]` type is validated this way with the rules of the type it is of.

The whole model is validated when the form asks with `EditContext.ValidateAsync`, which a form's submit uses. `EditContext.Validate`, which is obsolete, can't wait: with this validator the form throws, as it does for any asynchronous validator.

Only errors are messages of the form, so only they keep it from being submitted. Warnings and information are its notices: `Blazor.ValidationNotice`1` shows those of a field, [ValidationNoticeSummary](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.validation.blazor/validationnoticesummary.md) all of them, and [ValidationNoticesExtensions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions.md) gives them to a component of the application.

A failure is shown at the input of the object and member its path names, those of nested objects and of the items of a list included. The validator is found by the model's type among those the generated `Add...Validators` methods registered ( `Validation.ObjectValidators`), and the generated validators say which objects they validate ( `Validation.ValidatedFields`), with no reflection. A model without a validator is an error. A form shows no more failures than `ValidationLimits.MaxFailures`, and says in its summary when there are more.

## Constructors

- [LaunchPadValidator](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator/constructors.md#constructor)

## Methods

- [Dispose](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator/methods.md#dispose) -- Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
