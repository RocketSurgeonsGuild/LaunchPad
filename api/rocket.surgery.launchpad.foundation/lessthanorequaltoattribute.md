# LessThanOrEqualToAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.548`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.3f7817e5c6a5a001482209b3fd71d69a2b6d71ea/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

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

- [LessThanOrEqualToAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [LessThanOrEqualToAttribute(object)](/LaunchPad/api/rocket.surgery.launchpad.foundation/lessthanorequaltoattribute/constructors.md#constructor-object)
