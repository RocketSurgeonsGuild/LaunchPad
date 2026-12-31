# ValidationNotice<TValue> Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [ValidationNotice<TValue>](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1.md)
- Kind: `Properties`
- Members: `1`

Shows the warnings and information of one field of the surrounding `Forms.EditForm`, as `Forms.ValidationMessage`1` shows its errors: a `div` for each, of the class `validation-warning` or `validation-info`.

<a id="for"></a>

## For

- Name: `For`
- Modifiers: `nullable` `get; set`
- Returns: `Expression<Func<TValue>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/Validation.Blazor/ValidationNotice.cs)

The field: `For="() => Model.Name"`.

```csharp
public Expression<Func<TValue>>? For { get; set; }
```
