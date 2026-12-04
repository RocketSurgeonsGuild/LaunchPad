# LengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [LengthAttribute(int, int)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/lengthattribute/constructors.md#constructor-int-int) -- The member, a string or a collection, must have a number of characters or items between two bounds.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/lengthattribute/properties.md#max) : `int` `get` -- The most it may have.
- [Min](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/lengthattribute/properties.md#min) : `int` `get` -- The least it may have.
