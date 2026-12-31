# ComparisonRuleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation.md)
- Type: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)
- Kind: `Properties`
- Members: `2`

The base of the rules that compare the member with a constant, or with another member of the same value.

<a id="member"></a>

## Member

- Name: `Member`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)

The name of the member this one is compared with, in place of a constant.

```csharp
public string? Member { get; init; }
```

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L48)

The constant the member is compared with.

```csharp
public object? Value { get; }
```
