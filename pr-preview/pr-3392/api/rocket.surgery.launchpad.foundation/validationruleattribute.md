# ValidationRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1337`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.cdf7b38a8a5268222af9d9133cfcf0fd08e96fd0/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs)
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

This is how an application adds a rule of its own: a `static` method that returns `Boolean` (or a `ValueTask<bool>`, for an asynchronous rule) with a [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md), and an extension method, an attribute or both pointing at it.

## Constructors

- [ValidationRuleAttribute(Type, string)](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation/validationruleattribute/constructors.md#constructor-type-string) -- Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

## Properties

- [Method](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation/validationruleattribute/properties.md#method) : `string` `get` -- The method's name.
- [Type](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation/validationruleattribute/properties.md#type) : `Type` `get` -- The type that declares the method.
