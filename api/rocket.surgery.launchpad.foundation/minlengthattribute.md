# MinLengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.599`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [MinLengthAttribute(int)](/LaunchPad/api/rocket.surgery.launchpad.foundation/minlengthattribute/constructors.md#constructor-int) -- The member, a string or a collection, must have at least this many characters or items.

## Properties

- [Min](/LaunchPad/api/rocket.surgery.launchpad.foundation/minlengthattribute/properties.md#min) : `int` `get` -- The length.
