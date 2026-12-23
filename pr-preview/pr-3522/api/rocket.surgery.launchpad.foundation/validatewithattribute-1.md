# ValidateWithAttribute<TValidator>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3522/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1422`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3522-merge.Sha.3dd03587aa59d34bda023e25eceff4a16ade7160/src/Foundation/Validation/Rules/ValidateWithAttribute.cs)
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

- [ValidateWithAttribute](/LaunchPad/pr-preview/pr-3522/api/rocket.surgery.launchpad.foundation/validatewithattribute-1/constructors.md#constructor)
