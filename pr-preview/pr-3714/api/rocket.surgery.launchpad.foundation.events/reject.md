# Reject

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/Outcome.cs)
- Implements: `IEquatable<Reject>`

The event can never be handled. The message goes to the dead-letter queue at once.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record Reject
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.Reject>
{
    // ...
}
```

## Constructors

- [Reject(string)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/constructors.md#constructor-string) -- The event can never be handled. The message goes to the dead-letter queue at once.

## Properties

- [Description](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/properties.md#description) : `string?` `get; init` -- What else there is to say about it, which is kept with the message too.
- [Reason](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/properties.md#reason) : `string` `get; init` -- Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/rejectreasons.md).

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#clone) : [Reject](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject.md)
- [Deconstruct(string)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#deconstruct-string)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Reject?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#equals-reject) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(Reject?, Reject?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#op-equality-reject-reject) : `bool` `static`
- [op_Inequality(Reject?, Reject?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#op-inequality-reject-reject) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/reject/methods.md#tostring) : `string` -- Returns a string that represents the current object.
