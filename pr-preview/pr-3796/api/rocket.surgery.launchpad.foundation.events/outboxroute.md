# OutboxRoute

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/eventing/src/Foundation.Events/OutboxRoute.cs)
- Implements: `IEquatable<OutboxRoute>`

Which event of which event host a message is.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed readonly struct OutboxRoute
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.OutboxRoute>
{
    // ...
}
```

## Constructors

- [OutboxRoute(string, string)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/constructors.md#constructor-string-string) -- Which event of which event host a message is.

## Properties

- [EventHost](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/properties.md#eventhost) : `string` `get; init` -- The full name of the event host.
- [EventName](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.

## Methods

- [Deconstruct(string, string)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#deconstruct-string-string)
- [Equals(object)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#equals-object) : `bool` -- Indicates whether this instance and a specified object are equal.
- [Equals(OutboxRoute)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#equals-outboxroute) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#gethashcode) : `int` -- Returns the hash code for this instance.
- [op_Equality(OutboxRoute, OutboxRoute)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#op-equality-outboxroute-outboxroute) : `bool` `static`
- [op_Inequality(OutboxRoute, OutboxRoute)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#op-inequality-outboxroute-outboxroute) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#tostring) : `string` -- Returns the fully qualified type name of this instance.
