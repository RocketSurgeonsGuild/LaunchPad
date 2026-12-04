# LessThanOrEqualToAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1358`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3389-merge.Sha.7bbf75aedcde2f5140dfd5f53ad238eb73e9de43/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

The member must be less than or equal to a constant, or another member.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class LessThanOrEqualToAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.ComparisonRuleAttribute
{
    // ...
}
```

## Constructors

- [LessThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [LessThanOrEqualToAttribute(object)](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute/constructors.md#constructor-object)
