# NoContent

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/foundation/src/Foundation/Problems.cs)
- Implements: `IEquatable<NoContent>`

The value case of a union response that answers with nothing: `union DeleteRocketResult(NoContent, NotFound)`. HTTP 204, gRPC `Empty`, GraphQL `true`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed readonly struct NoContent
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.NoContent>
{
    // ...
}
```

## Remarks

An operation that cannot fail needs no union: its request is an `IRequest`, which has no response.

## Properties

- [Value](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/properties.md#value) : [NoContent](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent.md) `static` `get` -- The value.

## Methods

- [Equals(object)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/methods.md#equals-object) : `bool` -- Indicates whether this instance and a specified object are equal.
- [Equals(NoContent)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/methods.md#equals-nocontent) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/methods.md#gethashcode) : `int` -- Returns the hash code for this instance.
- [op_Equality(NoContent, NoContent)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/methods.md#op-equality-nocontent-nocontent) : `bool` `static`
- [op_Inequality(NoContent, NoContent)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/methods.md#op-inequality-nocontent-nocontent) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/nocontent/methods.md#tostring) : `string` -- Returns the fully qualified type name of this instance.
