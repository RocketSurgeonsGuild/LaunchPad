# EqualAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.foundation.md)
- Type: [EqualAttribute](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.foundation/equalattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must equal a constant, or another member.

<a id="constructor"></a>

## EqualAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L122)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L125)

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
