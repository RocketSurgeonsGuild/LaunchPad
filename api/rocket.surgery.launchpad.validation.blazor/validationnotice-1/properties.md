# ValidationNotice<TValue> Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [ValidationNotice<TValue>](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor/validationnotice-1.md)
- Kind: `Properties`
- Members: `1`

Shows the warnings and information of one field of the surrounding `Forms.EditForm`, as `Forms.ValidationMessage`1` shows its errors: a `div` for each, of the class `validation-warning` or `validation-info`.

<a id="for"></a>

## For

- Name: `For`
- Modifiers: `nullable` `get; set`
- Returns: `Expression<Func<TValue>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.1371d30c789ba47a278aa2fad084430eb26d5cca/foundation/src/Validation.Blazor/ValidationNotice.cs)

The field: `For="() => Model.Name"`.

```csharp
public Expression<Func<TValue>>? For { get; set; }
```
