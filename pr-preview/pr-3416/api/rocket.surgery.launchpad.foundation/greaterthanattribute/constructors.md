# GreaterThanAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3416/api/rocket.surgery.launchpad.foundation.md)
- Type: [GreaterThanAttribute](/LaunchPad/pr-preview/pr-3416/api/rocket.surgery.launchpad.foundation/greaterthanattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than a constant, or another member.

<a id="constructor"></a>

## GreaterThanAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3416-merge.Sha.b881a63fbf9ecd2edf5cd935940d47b1b231d5e8/src/Foundation/Validation/Rules/RuleAttributes.cs#L154)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3416/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

```csharp
public sealed class GreaterThanAttribute
{
    public GreaterThanAttribute()
    {
        // ...
    }
}
```

<a id="constructor-object"></a>

## GreaterThanAttribute(object)

- Name: `Constructor(object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3416-merge.Sha.b881a63fbf9ecd2edf5cd935940d47b1b231d5e8/src/Foundation/Validation/Rules/RuleAttributes.cs#L157)

```csharp
public sealed class GreaterThanAttribute
{
    public GreaterThanAttribute(
        object value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object`)
