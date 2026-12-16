# LessThanOrEqualToAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.554`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.293b4b9e453d047b975e8a056f39fedf433fd590/src/Foundation/Validation/Rules/RuleAttributes.cs)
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
