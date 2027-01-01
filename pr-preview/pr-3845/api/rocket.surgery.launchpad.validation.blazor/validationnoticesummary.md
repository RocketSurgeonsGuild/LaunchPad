# ValidationNoticeSummary

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)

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

- [ValidationNoticeSummary](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.validation.blazor/validationnoticesummary/constructors.md#constructor)
