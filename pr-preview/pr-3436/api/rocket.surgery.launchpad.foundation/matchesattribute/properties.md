# MatchesAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3436/api/rocket.surgery.launchpad.foundation.md)
- Type: [MatchesAttribute](/LaunchPad/pr-preview/pr-3436/api/rocket.surgery.launchpad.foundation/matchesattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a string, must match a regular expression.

<a id="options"></a>

## Options

- Name: `Options`
- Modifiers: `get; init`
- Returns: `RegexOptions`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3436-merge.Sha.905ae8900187b30e1c5f10f64328fd40353bb743/src/Foundation/Validation/Rules/RuleAttributes.cs)

The pattern's options.

```csharp
public RegexOptions Options { get; init; }
```

<a id="pattern"></a>

## Pattern

- Name: `Pattern`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3436-merge.Sha.905ae8900187b30e1c5f10f64328fd40353bb743/src/Foundation/Validation/Rules/RuleAttributes.cs#L308)

The pattern.

```csharp
public string Pattern { get; }
```
