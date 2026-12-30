# LessThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.md)
- Type: [LessThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be less than or equal to a constant, or another member.

<a id="constructor"></a>

## LessThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/Foundation/Validation/Rules/RuleAttributes.cs#L202)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

```csharp
public sealed class LessThanOrEqualToAttribute
{
    public LessThanOrEqualToAttribute()
    {
        // ...
    }
}
```

<a id="constructor-object"></a>

## LessThanOrEqualToAttribute(object)

- Name: `Constructor(object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/Foundation/Validation/Rules/RuleAttributes.cs#L205)

```csharp
public sealed class LessThanOrEqualToAttribute
{
    public LessThanOrEqualToAttribute(
        object value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object`)
