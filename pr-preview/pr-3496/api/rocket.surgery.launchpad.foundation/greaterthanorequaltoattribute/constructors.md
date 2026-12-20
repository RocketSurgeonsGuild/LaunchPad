# GreaterThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3496/api/rocket.surgery.launchpad.foundation.md)
- Type: [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3496/api/rocket.surgery.launchpad.foundation/greaterthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than or equal to a constant, or another member.

<a id="constructor"></a>

## GreaterThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3496-merge.Sha.bd1f65adbdf1cf8f95e2fb521a3de4e62086092e/src/Foundation/Validation/Rules/RuleAttributes.cs#L170)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3496/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3496-merge.Sha.bd1f65adbdf1cf8f95e2fb521a3de4e62086092e/src/Foundation/Validation/Rules/RuleAttributes.cs#L173)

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
