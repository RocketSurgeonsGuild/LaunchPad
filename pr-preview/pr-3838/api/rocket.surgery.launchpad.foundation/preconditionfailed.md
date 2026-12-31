# PreconditionFailed

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1583`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.a2b2887b72623cf1d6a00ee8bb4802d94245bfda/foundation/src/Foundation/Problems.cs)
- Inherits: [Problem](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/problem.md)
- Implements: `IEquatable<PreconditionFailed>`

The caller's copy is out of date: the version it sent (an `If-Match` entity tag) is no longer the current one, so the change wasn't made. HTTP 412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record PreconditionFailed
    : Rocket.Surgery.LaunchPad.Foundation.Problem,
      System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.PreconditionFailed>
{
    // ...
}
```

## Remarks

[Conflict](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/conflict.md) is for a request that can't be carried out against data the caller couldn't have known about (a name already taken, a reference that is gone); this is for optimistic concurrency, where the caller loads the value again and retries.

## Constructors

- [PreconditionFailed(string?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/constructors.md#constructor-string) -- The caller's copy is out of date: the version it sent (an `If-Match` entity tag) is no longer the current one, so the change wasn't made. HTTP 412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#clone) : [PreconditionFailed](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed.md)
- [Deconstruct(string?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#deconstruct-string)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Problem?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#equals-problem) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [Equals(PreconditionFailed?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#equals-preconditionfailed) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(PreconditionFailed?, PreconditionFailed?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#op-equality-preconditionfailed-preconditionfailed) : `bool` `static`
- [op_Inequality(PreconditionFailed?, PreconditionFailed?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#op-inequality-preconditionfailed-preconditionfailed) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/preconditionfailed/methods.md#tostring) : `string` -- Returns a string that represents the current object.
