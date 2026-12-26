# NotEqualAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1428`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3528-merge.Sha.a42408fe660d4f95a4b2940620b2ec976ece63bc/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

The member must not equal a constant, or another member.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class NotEqualAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.ComparisonRuleAttribute
{
    // ...
}
```

## Constructors

- [NotEqualAttribute](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation/notequalattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [NotEqualAttribute(object)](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation/notequalattribute/constructors.md#constructor-object)
