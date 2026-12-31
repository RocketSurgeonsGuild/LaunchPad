# GreaterThanAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1891`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3826-merge.Sha.173bc91969bc1d5942057b51656ace6c13966b02/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [ComparisonRuleAttribute](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/comparisonruleattribute.md)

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

- [GreaterThanAttribute](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/greaterthanattribute/constructors.md#constructor) -- Compares with the member named by [ComparisonRuleAttribute.Member](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member).
- [GreaterThanAttribute(object)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/greaterthanattribute/constructors.md#constructor-object)
