# ValidationNoticeSummary

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3817-merge.Sha.e526c222144fe421a3d44e3dd280067deae6d215/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)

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

- [ValidationNoticeSummary](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.validation.blazor/validationnoticesummary/constructors.md#constructor)
