# RuleDefaultsAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.749`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs)
- Inherits: `Attribute`

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class RuleDefaultsAttribute
    : System.Attribute
{
    // ...
}
```

## Constructors

- [RuleDefaultsAttribute(string, string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute/constructors.md#constructor-string-string) -- The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

## Properties

- [Code](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute/properties.md#code) : `string` `get` -- The code of the rule's failures.
- [Message](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute/properties.md#message) : `string` `get` -- The message template of the rule's failures.
