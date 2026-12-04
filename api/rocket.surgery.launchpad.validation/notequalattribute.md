# NotEqualAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/comparisonruleattribute.md)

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

- [NotEqualAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/notequalattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member).
- [NotEqualAttribute(object)](/LaunchPad/api/rocket.surgery.launchpad.validation/notequalattribute/constructors.md#constructor-object)
