# NotEqualAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1379`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3463-merge.Sha.e43178c13ecf4b2d814b8c5f295474d227c1a2ff/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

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

- [NotEqualAttribute](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation/notequalattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [NotEqualAttribute(object)](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation/notequalattribute/constructors.md#constructor-object)
