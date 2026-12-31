# IdempotencyCaller

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs)
- Implements: `IEquatable<IdempotencyCaller>`

Whose idempotency key it is, as an [IIdempotencyScope](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md) answers it: a caller with a name of its own, nobody ( [IdempotencyCaller.Anonymous](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#anonymous)), or a caller that can't be told from another ( [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown)), whose request fails.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed readonly struct IdempotencyCaller
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.IdempotencyCaller>
{
    // ...
}
```

## Remarks

The default value is [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown), so what a scope forgets to say never lets two callers share a stored response.

## Properties

- [Anonymous](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#anonymous) : [IdempotencyCaller](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller.md) `static` `get` -- There is no caller, such as in a request nobody signed in for: the key belongs to the operation, and everyone without a name shares it.
- [IsUnknown](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#isunknown) : `bool` `get` -- Whether there is a caller that can't be told from others.
- [Name](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#name) : `string?` `get` -- What tells the caller from every other one, or null when nothing does or there is none.
- [Unknown](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown) : [IdempotencyCaller](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller.md) `static` `get` -- There is a caller, and nothing tells it from others, so that it could get the response stored for one of them: a request with a key fails.

## Methods

- [Equals(object)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#equals-object) : `bool` -- Indicates whether this instance and a specified object are equal.
- [Equals(IdempotencyCaller)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#equals-idempotencycaller) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#gethashcode) : `int` -- Returns the hash code for this instance.
- [Named(string?)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#named-string) : [IdempotencyCaller](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller.md) `static` -- A caller by what tells it from every other one: the ID of a user, of a tenant or of a client application.
- [op_Equality(IdempotencyCaller, IdempotencyCaller)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#op-equality-idempotencycaller-idempotencycaller) : `bool` `static`
- [op_Inequality(IdempotencyCaller, IdempotencyCaller)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#op-inequality-idempotencycaller-idempotencycaller) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#tostring) : `string` -- Returns the fully qualified type name of this instance.
