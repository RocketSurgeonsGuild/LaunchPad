# RuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: `Attribute`

The base of the attributes that put a rule on a member. Each has the name of the rule a `Validate` function declares with `Validation.IMemberRules`2`, and checks the same thing. An application's own derive from it and carry a [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationruleattribute.md).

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

- [Code](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/ruleattribute/properties.md#code) : `string?` `get; init` -- The code of the rule's failures, in place of the rule's own.
- [Message](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/ruleattribute/properties.md#message) : `string?` `get; init` -- The message template of the rule's failures, in place of the rule's own.
- [Severity](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/ruleattribute/properties.md#severity) : [ValidationSeverity](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationseverity.md) `get; init` -- How serious the rule's failures are.
