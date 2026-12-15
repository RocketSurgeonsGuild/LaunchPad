# MatchesAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3466/api/rocket.surgery.launchpad.foundation.md)
- Type: [MatchesAttribute](/LaunchPad/pr-preview/pr-3466/api/rocket.surgery.launchpad.foundation/matchesattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a string, must match a regular expression.

<a id="options"></a>

## Options

- Name: `Options`
- Modifiers: `get; init`
- Returns: `RegexOptions`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3466-merge.Sha.70afc253c110587c81d86511a1022ec41ae8c934/src/Foundation/Validation/Rules/RuleAttributes.cs)

The pattern's options.

```csharp
public RegexOptions Options { get; init; }
```

<a id="pattern"></a>

## Pattern

- Name: `Pattern`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3466-merge.Sha.70afc253c110587c81d86511a1022ec41ae8c934/src/Foundation/Validation/Rules/RuleAttributes.cs#L308)

The pattern.

```csharp
public string Pattern { get; }
```
