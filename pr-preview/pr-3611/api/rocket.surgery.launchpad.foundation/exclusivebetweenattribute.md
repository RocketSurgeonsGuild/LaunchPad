# ExclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [ExclusiveBetweenAttribute(object, object)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/constructors.md#constructor-object-object) -- The member must be between two constants, neither of which it may equal.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/properties.md#max) : `object` `get` -- The upper bound.
- [Min](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/properties.md#min) : `object` `get` -- The lower bound.
