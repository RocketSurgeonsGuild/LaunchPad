# MatchesAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3469/api/rocket.surgery.launchpad.foundation.md)
- Type: [MatchesAttribute](/LaunchPad/pr-preview/pr-3469/api/rocket.surgery.launchpad.foundation/matchesattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a string, must match a regular expression.

<a id="options"></a>

## Options

- Name: `Options`
- Modifiers: `get; init`
- Returns: `RegexOptions`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3469-merge.Sha.501ce3db986a310f98c02d75ee8d5d3c047c0110/src/Foundation/Validation/Rules/RuleAttributes.cs)

The pattern's options.

```csharp
public RegexOptions Options { get; init; }
```

<a id="pattern"></a>

## Pattern

- Name: `Pattern`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3469-merge.Sha.501ce3db986a310f98c02d75ee8d5d3c047c0110/src/Foundation/Validation/Rules/RuleAttributes.cs#L308)

The pattern.

```csharp
public string Pattern { get; }
```
