# OutboxRoute

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/Foundation.Events/OutboxRoute.cs)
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

- [OutboxRoute(string, string)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/constructors.md#constructor-string-string) -- Which event of which event host a message is.

## Properties

- [EventHost](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/properties.md#eventhost) : `string` `get; init` -- The full name of the event host.
- [EventName](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.

## Methods

- [Deconstruct(string, string)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#deconstruct-string-string)
- [Equals(object)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#equals-object) : `bool` -- Indicates whether this instance and a specified object are equal.
- [Equals(OutboxRoute)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#equals-outboxroute) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#gethashcode) : `int` -- Returns the hash code for this instance.
- [op_Equality(OutboxRoute, OutboxRoute)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#op-equality-outboxroute-outboxroute) : `bool` `static`
- [op_Inequality(OutboxRoute, OutboxRoute)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#op-inequality-outboxroute-outboxroute) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute/methods.md#tostring) : `string` -- Returns the fully qualified type name of this instance.
