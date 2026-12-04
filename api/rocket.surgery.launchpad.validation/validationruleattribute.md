# ValidationRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/ValidationRuleAttribute.cs)
- Inherits: `Attribute`

Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class ValidationRuleAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

This is how an application adds a rule of its own: a `static` method that returns `Boolean` (or a `ValueTask<bool>`, for an asynchronous rule) with a [RuleDefaultsAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/ruledefaultsattribute.md), and an extension method, an attribute or both pointing at it.

## Constructors

- [ValidationRuleAttribute(Type, string)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationruleattribute/constructors.md#constructor-type-string) -- Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

## Properties

- [Method](/LaunchPad/api/rocket.surgery.launchpad.validation/validationruleattribute/properties.md#method) : `string` `get` -- The method's name.
- [Type](/LaunchPad/api/rocket.surgery.launchpad.validation/validationruleattribute/properties.md#type) : `Type` `get` -- The type that declares the method.
