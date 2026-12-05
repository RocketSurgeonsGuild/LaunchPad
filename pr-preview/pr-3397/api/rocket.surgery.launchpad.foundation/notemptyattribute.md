# NotEmptyAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3397/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1333`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3397-merge.Sha.1a0e2cb971839888130a96910495bdf88ceff8ad/src/Foundation/Validation/Rules/NotEmptyAttribute.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3397/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [NotEmptyAttribute](/LaunchPad/pr-preview/pr-3397/api/rocket.surgery.launchpad.foundation/notemptyattribute/constructors.md#constructor)
