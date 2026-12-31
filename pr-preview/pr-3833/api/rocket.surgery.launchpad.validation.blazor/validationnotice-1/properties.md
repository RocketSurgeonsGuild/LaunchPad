# ValidationNotice<TValue> Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [ValidationNotice<TValue>](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1.md)
- Kind: `Properties`
- Members: `1`

Shows the warnings and information of one field of the surrounding `Forms.EditForm`, as `Forms.ValidationMessage`1` shows its errors: a `div` for each, of the class `validation-warning` or `validation-info`.

<a id="for"></a>

## For

- Name: `For`
- Modifiers: `nullable` `get; set`
- Returns: `Expression<Func<TValue>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/foundation/src/Validation.Blazor/ValidationNotice.cs)

The field: `For="() => Model.Name"`.

```csharp
public Expression<Func<TValue>>? For { get; set; }
```
