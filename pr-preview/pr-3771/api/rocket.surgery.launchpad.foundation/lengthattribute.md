# LengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1750`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [LengthAttribute(int, int)](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/lengthattribute/constructors.md#constructor-int-int) -- The member, a string or a collection, must have a number of characters or items between two bounds.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/lengthattribute/properties.md#max) : `int` `get` -- The most it may have.
- [Min](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/lengthattribute/properties.md#min) : `int` `get` -- The least it may have.
