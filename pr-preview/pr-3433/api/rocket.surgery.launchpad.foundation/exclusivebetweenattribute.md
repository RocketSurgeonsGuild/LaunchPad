# ExclusiveBetweenAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3433/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1379`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3433-merge.Sha.4e4900d4be1e666ef9289365680447c745741a38/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3433/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [ExclusiveBetweenAttribute(object, object)](/LaunchPad/pr-preview/pr-3433/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/constructors.md#constructor-object-object) -- The member must be between two constants, neither of which it may equal.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3433/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/properties.md#max) : `object` `get` -- The upper bound.
- [Min](/LaunchPad/pr-preview/pr-3433/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute/properties.md#min) : `object` `get` -- The lower bound.
