# NotEmptyAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1349`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.13067ed179975e0ecd902562eb03d727fc8284ff/src/Validation/Rules/NotEmptyAttribute.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [NotEmptyAttribute](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/notemptyattribute/constructors.md#constructor)
