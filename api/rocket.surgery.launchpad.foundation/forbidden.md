# Forbidden

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.755`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/foundation/src/Foundation/Problems.cs)
- Inherits: [Problem](/LaunchPad/api/rocket.surgery.launchpad.foundation/problem.md)
- Implements: `IEquatable<Forbidden>`

The caller may not do this. HTTP 403, gRPC `PermissionDenied`, GraphQL `FORBIDDEN`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record Forbidden
    : Rocket.Surgery.LaunchPad.Foundation.Problem,
      System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.Forbidden>
{
    // ...
}
```

## Constructors

- [Forbidden(string?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/constructors.md#constructor-string) -- The caller may not do this. HTTP 403, gRPC `PermissionDenied`, GraphQL `FORBIDDEN`.

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#clone) : [Forbidden](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden.md)
- [Deconstruct(string?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#deconstruct-string)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Problem?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#equals-problem) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [Equals(Forbidden?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#equals-forbidden) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(Forbidden?, Forbidden?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#op-equality-forbidden-forbidden) : `bool` `static`
- [op_Inequality(Forbidden?, Forbidden?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#op-inequality-forbidden-forbidden) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.foundation/forbidden/methods.md#tostring) : `string` -- Returns a string that represents the current object.
