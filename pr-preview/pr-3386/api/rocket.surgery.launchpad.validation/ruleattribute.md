# RuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1349`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.13067ed179975e0ecd902562eb03d727fc8284ff/src/Validation/Rules/RuleAttributes.cs)
- Inherits: `Attribute`

The base of the attributes that put a rule on a member. Each has the name of the rule a `Validate` function declares with `Validation.IMemberRules`2`, and checks the same thing. An application's own derive from it and carry a [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationruleattribute.md).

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

- [Code](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/ruleattribute/properties.md#code) : `string?` `get; init` -- The code of the rule's failures, in place of the rule's own.
- [Message](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/ruleattribute/properties.md#message) : `string?` `get; init` -- The message template of the rule's failures, in place of the rule's own.
- [Severity](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/ruleattribute/properties.md#severity) : [ValidationSeverity](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationseverity.md) `get; init` -- How serious the rule's failures are.
