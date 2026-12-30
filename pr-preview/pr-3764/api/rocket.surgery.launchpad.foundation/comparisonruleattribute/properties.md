# ComparisonRuleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.md)
- Type: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)
- Kind: `Properties`
- Members: `2`

The base of the rules that compare the member with a constant, or with another member of the same value.

<a id="member"></a>

## Member

- Name: `Member`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)

The name of the member this one is compared with, in place of a constant.

```csharp
public string? Member { get; init; }
```

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L48)

The constant the member is compared with.

```csharp
public object? Value { get; }
```
