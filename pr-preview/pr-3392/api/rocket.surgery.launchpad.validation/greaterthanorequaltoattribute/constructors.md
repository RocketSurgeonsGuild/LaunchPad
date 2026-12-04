# GreaterThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/greaterthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than or equal to a constant, or another member.

<a id="constructor"></a>

## GreaterThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/Rules/RuleAttributes.cs#L170)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).

```csharp
public sealed class GreaterThanOrEqualToAttribute
{
    public GreaterThanOrEqualToAttribute()
    {
        // ...
    }
}
```

<a id="constructor-object"></a>

## GreaterThanOrEqualToAttribute(object)

- Name: `Constructor(object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/Rules/RuleAttributes.cs#L173)

```csharp
public sealed class GreaterThanOrEqualToAttribute
{
    public GreaterThanOrEqualToAttribute(
        object value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object`)
