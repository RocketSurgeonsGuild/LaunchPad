# ComparisonRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1332`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.467185d771328819bd5d4fa02bf7612599b83795/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [Member](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#member) : `string?` `get; init` -- The name of the member this one is compared with, in place of a constant.
- [Value](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/comparisonruleattribute/properties.md#value) : `object?` `get` -- The constant the member is compared with.
