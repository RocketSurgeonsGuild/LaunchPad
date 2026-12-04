# MaxLengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ruleattribute.md)

The member, a string or a collection, must have at most this many characters or items.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class MaxLengthAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [MaxLengthAttribute(int)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/maxlengthattribute/constructors.md#constructor-int) -- The member, a string or a collection, must have at most this many characters or items.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/maxlengthattribute/properties.md#max) : `int` `get` -- The length.
