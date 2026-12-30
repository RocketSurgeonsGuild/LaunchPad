# InclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.670`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/Foundation/Validation/Rules/RuleAttributes.cs)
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
