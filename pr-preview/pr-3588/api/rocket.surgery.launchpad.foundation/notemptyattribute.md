# NotEmptyAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3588/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1472`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3588-merge.Sha.c95df8bdc86d67f70119d7df595fca593e0ec06e/src/Foundation/Validation/Rules/NotEmptyAttribute.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3588/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The member must not be `null`, the default of its type, a string of white space or a collection with no items.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class NotEmptyAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [NotEmptyAttribute](/LaunchPad/pr-preview/pr-3588/api/rocket.surgery.launchpad.foundation/notemptyattribute/constructors.md#constructor)
