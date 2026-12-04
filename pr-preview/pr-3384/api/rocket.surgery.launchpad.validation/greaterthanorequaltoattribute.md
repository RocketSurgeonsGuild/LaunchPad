# GreaterThanOrEqualToAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1331`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.20fb23485f59717235afef62f0dc527d1e87bbe1/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/comparisonruleattribute.md)

The member must be greater than or equal to a constant, or another member.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class GreaterThanOrEqualToAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.ComparisonRuleAttribute
{
    // ...
}
```

## Constructors

- [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/greaterthanorequaltoattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).
- [GreaterThanOrEqualToAttribute(object)](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/greaterthanorequaltoattribute/constructors.md#constructor-object)
