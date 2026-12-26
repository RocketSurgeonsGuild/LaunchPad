# ValidateWithAttribute<TValidator>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1429`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3528-merge.Sha.f86653ad67fb6a0d7173a9a1232ede86dfe80778/src/Foundation/Validation/Rules/ValidateWithAttribute.cs)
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

- [ValidateWithAttribute](/LaunchPad/pr-preview/pr-3528/api/rocket.surgery.launchpad.foundation/validatewithattribute-1/constructors.md#constructor)
