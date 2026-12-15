# GreaterThanOrEqualToAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3467/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1384`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3467-merge.Sha.b3185170ed095b8411329037dee8238326fbc9c9/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3467/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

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

- [GreaterThanOrEqualToAttribute](/LaunchPad/pr-preview/pr-3467/api/rocket.surgery.launchpad.foundation/greaterthanorequaltoattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3467/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [GreaterThanOrEqualToAttribute(object)](/LaunchPad/pr-preview/pr-3467/api/rocket.surgery.launchpad.foundation/greaterthanorequaltoattribute/constructors.md#constructor-object)
