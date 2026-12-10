# GreaterThanAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation.md)
- Type: [GreaterThanAttribute](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation/greaterthanattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than a constant, or another member.

<a id="constructor"></a>

## GreaterThanAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3415-merge.Sha.c4c4948a12b9cb1b1a42807e607418f9095baff1/src/Foundation/Validation/Rules/RuleAttributes.cs#L154)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3415-merge.Sha.c4c4948a12b9cb1b1a42807e607418f9095baff1/src/Foundation/Validation/Rules/RuleAttributes.cs#L157)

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
