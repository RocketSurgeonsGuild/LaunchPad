# LengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The member, a string or a collection, must have a number of characters or items between two bounds.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class LengthAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [LengthAttribute(int, int)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/lengthattribute/constructors.md#constructor-int-int) -- The member, a string or a collection, must have a number of characters or items between two bounds.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/lengthattribute/properties.md#max) : `int` `get` -- The most it may have.
- [Min](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/lengthattribute/properties.md#min) : `int` `get` -- The least it may have.
