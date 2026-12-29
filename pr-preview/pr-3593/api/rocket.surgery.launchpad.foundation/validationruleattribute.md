# ValidationRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1473`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3593-merge.Sha.389bfd6749ab42da7beeed942d985478900b4dd6/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs)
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

This is how an application adds a rule of its own: a `static` method that returns `Boolean` (or a `ValueTask<bool>`, for an asynchronous rule) with a [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md), and an extension method, an attribute or both pointing at it.

## Constructors

- [ValidationRuleAttribute(Type, string)](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation/validationruleattribute/constructors.md#constructor-type-string) -- Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

## Properties

- [Method](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation/validationruleattribute/properties.md#method) : `string` `get` -- The method's name.
- [Type](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation/validationruleattribute/properties.md#type) : `Type` `get` -- The type that declares the method.
