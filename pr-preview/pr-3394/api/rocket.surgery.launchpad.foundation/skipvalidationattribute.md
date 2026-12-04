# SkipValidationAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1365`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3394-merge.Sha.a9c045e3b072a6ad992cdfd024c1fc938c9b10e9/src/Foundation/Validation/Rules/SkipValidationAttribute.cs)
- Inherits: `Attribute`

On a member: the member's type has rules, and they are deliberately not applied here. On a type: the attributes of the type's members are not rules, so it gets no validator from them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class SkipValidationAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

A type is left out when its attributes were written for something else: the `System.ComponentModel.DataAnnotations` attributes of an Entity Framework entity, which describe its columns, are the usual case. A `Validate` function still declares rules for such a type, and the types that derive from it are not left out with it.

## Constructors

- [SkipValidationAttribute](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.foundation/skipvalidationattribute/constructors.md#constructor)
