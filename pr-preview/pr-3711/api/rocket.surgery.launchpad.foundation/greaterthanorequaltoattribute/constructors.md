# GreaterThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.md)
- Type: [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/greaterthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than or equal to a constant, or another member.

<a id="constructor"></a>

## GreaterThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L170)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L173)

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
