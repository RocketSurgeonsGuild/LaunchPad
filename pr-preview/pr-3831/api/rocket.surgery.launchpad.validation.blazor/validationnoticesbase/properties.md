# ValidationNoticesBase Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [ValidationNoticesBase](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase.md)
- Kind: `Properties`
- Members: `1`

Draws again when the validation of the surrounding form has something new to say.

<a id="additionalattributes"></a>

## AdditionalAttributes

- Name: `AdditionalAttributes`
- Modifiers: `nullable` `get; set`
- Returns: `IReadOnlyDictionary<string, object>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/foundation/src/Validation.Blazor/ValidationNotice.cs)

What else the element has: `class` replaces LaunchPad's.

```csharp
public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
```
