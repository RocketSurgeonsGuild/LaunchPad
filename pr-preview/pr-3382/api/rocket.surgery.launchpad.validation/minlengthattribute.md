# MinLengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1332`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.467185d771328819bd5d4fa02bf7612599b83795/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/ruleattribute.md)

The member, a string or a collection, must have at least this many characters or items.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class MinLengthAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [MinLengthAttribute(int)](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/minlengthattribute/constructors.md#constructor-int) -- The member, a string or a collection, must have at least this many characters or items.

## Properties

- [Min](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/minlengthattribute/properties.md#min) : `int` `get` -- The length.
