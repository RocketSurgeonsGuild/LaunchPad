# NotEqualAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1697`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3717-merge.Sha.1a52320a633459c85d763410af38e75e554ec824/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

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

- [NotEqualAttribute](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/notequalattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [NotEqualAttribute(object)](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/notequalattribute/constructors.md#constructor-object)
