# ComparisonRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1345`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3417-merge.Sha.69ec1de2e389f710014c0b3d0546be4ee567ea5c/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The base of the rules that compare the member with a constant, or with another member of the same value.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public abstract class ComparisonRuleAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Properties

- [Member](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#member) : `string?` `get; init` -- The name of the member this one is compared with, in place of a constant.
- [Value](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation/comparisonruleattribute/properties.md#value) : `object?` `get` -- The constant the member is compared with.
