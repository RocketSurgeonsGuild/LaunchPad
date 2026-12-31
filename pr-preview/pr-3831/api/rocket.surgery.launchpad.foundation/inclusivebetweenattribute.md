# InclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1560`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [InclusiveBetweenAttribute(object, object)](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute/constructors.md#constructor-object-object) -- The member must be between two constants, either of which it may equal.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute/properties.md#max) : `object` `get` -- The upper bound.
- [Min](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute/properties.md#min) : `object` `get` -- The lower bound.
