# Rocket.Surgery.LaunchPad.Validation.Blazor

- Package: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Version: `2.0.1-pr.1576`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3835-merge.Sha.afdea995bfa47550e44fe847a05862ce341c3465/foundation/src/Validation.Blazor)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.Blazor](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.Blazor)

## Namespaces

### Rocket.Surgery.LaunchPad.Validation.Blazor

- [LaunchPadValidator](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md) -- `class` `sealed` -- Validates the model of the surrounding `Forms.EditForm` with the validator LaunchPad generated for it, and reports the failures through the form's `Forms.EditContext` so the validation summary and messages show them.
- [ValidationNotice<TValue>](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1.md) -- `class` `sealed` -- Shows the warnings and information of one field of the surrounding `Forms.EditForm`, as `Forms.ValidationMessage`1` shows its errors: a `div` for each, of the class `validation-warning` or `validation-info`.
- [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md) -- `class` `abstract` -- Draws again when the validation of the surrounding form has something new to say.
- [ValidationNoticesExtensions](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions.md) -- `class` `static` -- The warnings and information a [LaunchPadValidator](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md) found, for a component that shows them its own way: draw them again when `EditContext.OnValidationStateChanged` is raised.
- [ValidationNoticeSummary](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.blazor/validationnoticesummary.md) -- `class` `sealed` -- Shows the warnings and information of the whole of the surrounding `Forms.EditForm`, as `Forms.ValidationSummary` shows its errors: a `ul` of the class `validation-notices`, whose items have the class `validation-warning` or `validation-info`. There is none where there is nothing to say.
