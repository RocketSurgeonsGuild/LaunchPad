# GreaterThanOrEqualToAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Type: [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/greaterthanorequaltoattribute.md)
- Kind: `Constructors`
- Members: `2`

The member must be greater than or equal to a constant, or another member.

<a id="constructor"></a>

## GreaterThanOrEqualToAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.20fb23485f59717235afef62f0dc527d1e87bbe1/src/Validation/Rules/RuleAttributes.cs#L170)

Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.20fb23485f59717235afef62f0dc527d1e87bbe1/src/Validation/Rules/RuleAttributes.cs#L173)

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
