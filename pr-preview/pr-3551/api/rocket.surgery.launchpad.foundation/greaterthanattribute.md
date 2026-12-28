# GreaterThanAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1461`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.a60b15988451e168c2f58fe8f0541d65e1617c8d/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

The member must be greater than a constant, or another member.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class GreaterThanAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.ComparisonRuleAttribute
{
    // ...
}
```

## Constructors

- [GreaterThanAttribute](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/greaterthanattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [GreaterThanAttribute(object)](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/greaterthanattribute/constructors.md#constructor-object)
