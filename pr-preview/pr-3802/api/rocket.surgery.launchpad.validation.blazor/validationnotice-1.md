# ValidationNotice<TValue>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1521`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)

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

- [ValidationNotice](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1/constructors.md#constructor)

## Properties

- [For](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1/properties.md#for) : `Expression<Func<TValue>>` `get; set` -- The field: `For="() => Model.Name"`.
