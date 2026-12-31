# GreaterThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation.md)
- Type: [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/greaterthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than or equal to a constant, or another member.

<a id="constructor"></a>

## GreaterThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L170)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L173)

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
