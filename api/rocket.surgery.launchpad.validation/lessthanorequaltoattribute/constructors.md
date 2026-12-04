# LessThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [LessThanOrEqualToAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/lessthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be less than or equal to a constant, or another member.

<a id="constructor"></a>

## LessThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs#L202)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs#L205)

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
