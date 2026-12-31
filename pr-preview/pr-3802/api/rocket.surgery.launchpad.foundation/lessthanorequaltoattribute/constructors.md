# LessThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.md)
- Type: [LessThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be less than or equal to a constant, or another member.

<a id="constructor"></a>

## LessThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L202)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L205)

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
