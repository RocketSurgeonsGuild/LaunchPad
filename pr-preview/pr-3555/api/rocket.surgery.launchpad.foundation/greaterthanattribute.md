# GreaterThanAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1446`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3555-merge.Sha.83cbb9f72095e33fe232d89dd36db672dbd16ab2/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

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

- [GreaterThanAttribute](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation/greaterthanattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [GreaterThanAttribute(object)](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation/greaterthanattribute/constructors.md#constructor-object)
