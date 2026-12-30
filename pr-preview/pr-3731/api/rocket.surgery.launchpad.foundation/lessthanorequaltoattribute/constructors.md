# LessThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation.md)
- Type: [LessThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be less than or equal to a constant, or another member.

<a id="constructor"></a>

## LessThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L202)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L205)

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
