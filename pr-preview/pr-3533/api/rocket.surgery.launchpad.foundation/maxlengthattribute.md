# MaxLengthAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3533/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1432`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3533-merge.Sha.9790aae8d0e191c3ee2826b7b3f3ad8923e04be3/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3533/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [MaxLengthAttribute(int)](/LaunchPad/pr-preview/pr-3533/api/rocket.surgery.launchpad.foundation/maxlengthattribute/constructors.md#constructor-int) -- The member, a string or a collection, must have at most this many characters or items.

## Properties

- [Max](/LaunchPad/pr-preview/pr-3533/api/rocket.surgery.launchpad.foundation/maxlengthattribute/properties.md#max) : `int` `get` -- The length.
