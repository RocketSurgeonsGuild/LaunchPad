# NotEqualAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation.md)
- Type: [NotEqualAttribute](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/notequalattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must not equal a constant, or another member.

<a id="constructor"></a>

## NotEqualAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L138)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

```csharp
public sealed class NotEqualAttribute
{
    public NotEqualAttribute()
    {
        // ...
    }
}
```

<a id="constructor-object"></a>

## NotEqualAttribute(object)

- Name: `Constructor(object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L141)

```csharp
public sealed class NotEqualAttribute
{
    public NotEqualAttribute(
        object value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object`)
