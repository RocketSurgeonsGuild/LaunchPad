# LessThanAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3546/api/rocket.surgery.launchpad.foundation.md)
- Type: [LessThanAttribute](/LaunchPad/pr-preview/pr-3546/api/rocket.surgery.launchpad.foundation/lessthanattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be less than a constant, or another member.

<a id="constructor"></a>

## LessThanAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3546-merge.Sha.1e5c1c915b808a8b857c3040c12e0159048815a2/src/Foundation/Validation/Rules/RuleAttributes.cs#L186)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3546/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

```csharp
public sealed class LessThanAttribute
{
    public LessThanAttribute()
    {
        // ...
    }
}
```

<a id="constructor-object"></a>

## LessThanAttribute(object)

- Name: `Constructor(object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3546-merge.Sha.1e5c1c915b808a8b857c3040c12e0159048815a2/src/Foundation/Validation/Rules/RuleAttributes.cs#L189)

```csharp
public sealed class LessThanAttribute
{
    public LessThanAttribute(
        object value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object`)
