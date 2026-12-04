# ExclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [ExclusiveBetweenAttribute(object, object)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute/constructors.md#constructor-object-object) -- The member must be between two constants, neither of which it may equal.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute/properties.md#max) : `object` `get` -- The upper bound.
- [Min](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute/properties.md#min) : `object` `get` -- The lower bound.
