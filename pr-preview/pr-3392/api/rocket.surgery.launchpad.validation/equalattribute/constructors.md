# EqualAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [EqualAttribute](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/equalattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must equal a constant, or another member.

<a id="constructor"></a>

## EqualAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/Rules/RuleAttributes.cs#L122)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).

```csharp
public sealed class EqualAttribute
{
    public EqualAttribute()
    {
        // ...
    }
}
```

<a id="constructor-object"></a>

## EqualAttribute(object)

- Name: `Constructor(object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/Rules/RuleAttributes.cs#L125)

```csharp
public sealed class EqualAttribute
{
    public EqualAttribute(
        object value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object`)
