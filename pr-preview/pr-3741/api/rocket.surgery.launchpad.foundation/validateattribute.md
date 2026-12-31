# ValidateAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/foundation/src/Foundation/Validation/Rules/ValidateAttribute.cs)
- Inherits: `Attribute`

The type is validated: the rule attributes of its members (LaunchPad's, and the `System.ComponentModel.DataAnnotations` ones) are rules, and it gets a validator from them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class ValidateAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

Without it the attributes of a type's members are not read, so the `System.ComponentModel.DataAnnotations` attributes of an Entity Framework entity or of a generated API client stay what they were written as. A class that derives from one that says `[Validate]` is validated too. A `Validate` function and a class validator need no marker: they declare rules for a type whether or not it says `[Validate]`.

## Constructors

- [ValidateAttribute](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validateattribute/constructors.md#constructor)
