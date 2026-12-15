# EqualAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation.md)
- Type: [EqualAttribute](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/equalattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must equal a constant, or another member.

<a id="constructor"></a>

## EqualAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3460-merge.Sha.589801e70c6a25046f73a0f322e1f275618cfc72/src/Foundation/Validation/Rules/RuleAttributes.cs#L122)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3460-merge.Sha.589801e70c6a25046f73a0f322e1f275618cfc72/src/Foundation/Validation/Rules/RuleAttributes.cs#L125)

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
