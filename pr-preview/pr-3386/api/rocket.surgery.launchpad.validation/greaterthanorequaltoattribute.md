# GreaterThanOrEqualToAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1336`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.50c3295b144fdb13ae78e5e431dd3431c637845e/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/comparisonruleattribute.md)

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

- [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/greaterthanorequaltoattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).
- [GreaterThanOrEqualToAttribute(object)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/greaterthanorequaltoattribute/constructors.md#constructor-object)
