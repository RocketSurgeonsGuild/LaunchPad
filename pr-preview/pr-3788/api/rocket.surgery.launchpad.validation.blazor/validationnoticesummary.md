# ValidationNoticeSummary

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1758`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)

Shows the warnings and information of the whole of the surrounding `Forms.EditForm`, as `Forms.ValidationSummary` shows its errors: a `ul` of the class `validation-notices`, whose items have the class `validation-warning` or `validation-info`. There is none where there is nothing to say.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public sealed class ValidationNoticeSummary
    : Rocket.Surgery.LaunchPad.Validation.Blazor.ValidationNoticesBase
{
    // ...
}
```

## Constructors

- [ValidationNoticeSummary](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.validation.blazor/validationnoticesummary/constructors.md#constructor)
