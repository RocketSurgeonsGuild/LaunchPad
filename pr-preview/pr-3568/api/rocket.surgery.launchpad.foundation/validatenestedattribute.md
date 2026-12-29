# ValidateNestedAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1463`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3568-merge.Sha.3a084ee87f10be02d49dfee7fc849867414f6180/src/Foundation/Validation/Rules/ValidateNestedAttribute.cs)
- Inherits: `Attribute`

The member is validated with the validator of its own type (a collection item by item), and its failures are put under the member.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class ValidateNestedAttribute
    : System.Attribute
{
    // ...
}
```

## Constructors

- [ValidateNestedAttribute](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.foundation/validatenestedattribute/constructors.md#constructor)
