# ValidateAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3520/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1421`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3520-merge.Sha.c05dab79159be4e8fcc215a92223ea003216dedb/src/Foundation/Validation/Rules/ValidateAttribute.cs)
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

- [ValidateAttribute](/LaunchPad/pr-preview/pr-3520/api/rocket.surgery.launchpad.foundation/validateattribute/constructors.md#constructor)
