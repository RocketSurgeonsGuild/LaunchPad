# InclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.750`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The member must be between two constants, either of which it may equal.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class InclusiveBetweenAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [InclusiveBetweenAttribute(object, object)](/LaunchPad/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute/constructors.md#constructor-object-object) -- The member must be between two constants, either of which it may equal.

## Properties

- [Max](/LaunchPad/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute/properties.md#max) : `object` `get` -- The upper bound.
- [Min](/LaunchPad/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute/properties.md#min) : `object` `get` -- The lower bound.
