# NotEqualAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [NotEqualAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/notequalattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must not equal a constant, or another member.

<a id="constructor"></a>

## NotEqualAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L138)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L141)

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
