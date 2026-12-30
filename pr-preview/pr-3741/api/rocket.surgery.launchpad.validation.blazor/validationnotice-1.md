# ValidationNotice<TValue>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1784`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)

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

- [ValidationNotice](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1/constructors.md#constructor)

## Properties

- [For](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1/properties.md#for) : `Expression<Func<TValue>>` `get; set` -- The field: `For="() => Model.Name"`.
