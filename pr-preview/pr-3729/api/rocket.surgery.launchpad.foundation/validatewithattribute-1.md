# ValidateWithAttribute<TValidator>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1601`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/foundation/src/Foundation/Validation/Rules/ValidateWithAttribute.cs)
- Inherits: `Attribute`

The member is validated with a validator named here, in place of the one of its own type.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class ValidateWithAttribute<TValidator>
    : System.Attribute
{
    // ...
}
```

## Type Parameters

- `TValidator` -- The validator.

## Constructors

- [ValidateWithAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation/validatewithattribute-1/constructors.md#constructor)
