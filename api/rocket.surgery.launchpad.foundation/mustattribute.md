# MustAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.672`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6858f21bb77f2c3be2403620bd380a29e89e8fa1/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class MustAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [MustAttribute(string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/mustattribute/constructors.md#constructor-string) -- The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

## Properties

- [Method](/LaunchPad/api/rocket.surgery.launchpad.foundation/mustattribute/properties.md#method) : `string` `get` -- The method's name.
