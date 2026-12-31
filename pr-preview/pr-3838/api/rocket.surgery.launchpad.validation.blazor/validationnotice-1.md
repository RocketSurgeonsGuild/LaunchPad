# ValidationNotice<TValue>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)

Shows the warnings and information of one field of the surrounding `Forms.EditForm`, as `Forms.ValidationMessage`1` shows its errors: a `div` for each, of the class `validation-warning` or `validation-info`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public sealed class ValidationNotice<TValue>
    : Rocket.Surgery.LaunchPad.Validation.Blazor.ValidationNoticesBase
{
    // ...
}
```

## Type Parameters

- `TValue` -- The type of the field.

## Constructors

- [ValidationNotice](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1/constructors.md#constructor)

## Properties

- [For](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1/properties.md#for) : `Expression<Func<TValue>>` `get; set` -- The field: `For="() => Model.Name"`.
