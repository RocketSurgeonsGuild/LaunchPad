# ValidateWithAttribute<TValidator>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3424/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1350`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3424-merge.Sha.7e287d95b57d3080acff68289a98d586e0be8bbc/src/Foundation/Validation/Rules/ValidateWithAttribute.cs)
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

- [ValidateWithAttribute](/LaunchPad/pr-preview/pr-3424/api/rocket.surgery.launchpad.foundation/validatewithattribute-1/constructors.md#constructor)
