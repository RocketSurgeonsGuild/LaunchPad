# ExclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The member must be between two constants, neither of which it may equal.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class ExclusiveBetweenAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [ExclusiveBetweenAttribute(object, object)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/constructors.md#constructor-object-object) -- The member must be between two constants, neither of which it may equal.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/properties.md#max) : `object` `get` -- The upper bound.
- [Min](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/properties.md#min) : `object` `get` -- The lower bound.
