# RuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/Rules/RuleAttributes.cs)
- Inherits: `Attribute`

The base of the attributes that put a rule on a member. Each has the name of the rule a `Validate` function declares with `Validation.IMemberRules`2`, and checks the same thing. An application's own derive from it and carry a [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationruleattribute.md).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public abstract class RuleAttribute
    : System.Attribute
{
    // ...
}
```

## Properties

- [Code](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ruleattribute/properties.md#code) : `string?` `get; init` -- The code of the rule's failures, in place of the rule's own.
- [Message](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ruleattribute/properties.md#message) : `string?` `get; init` -- The message template of the rule's failures, in place of the rule's own.
- [Severity](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ruleattribute/properties.md#severity) : [ValidationSeverity](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationseverity.md) `get; init` -- How serious the rule's failures are.
