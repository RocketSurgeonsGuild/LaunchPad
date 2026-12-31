# ValidateNestedAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1560`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/foundation/src/Foundation/Validation/Rules/ValidateNestedAttribute.cs)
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

- [ValidateNestedAttribute](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/validatenestedattribute/constructors.md#constructor)
