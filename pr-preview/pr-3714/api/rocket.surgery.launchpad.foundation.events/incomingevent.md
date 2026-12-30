# IncomingEvent

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/eventing/src/Foundation.Events/IncomingEvent.cs)
- Implements: `IEquatable<IncomingEvent>`

One delivery of an event by a broker: its JSON, and what the message says about its publish.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record IncomingEvent
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.IncomingEvent>
{
    // ...
}
```

## Constructors

- [IncomingEvent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/constructors.md#constructor)

## Properties

- [Content](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#content) : `ReadOnlyMemory<byte>` `get; init` -- The event as JSON, in UTF-8.
- [DeliveryCount](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#deliverycount) : `int` `get; init` -- How often the event was delivered to this subscription, this delivery included: 1 for the first.
- [Id](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#id) : `string` `get; init` -- The ID of the publish, the same for every delivery of the event.
- [Name](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#name) : `string?` `get; init` -- The event's name on the wire, or null when the message doesn't say it.
- [Source](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#source) : `string?` `get; init` -- Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.
- [Time](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#time) : `DateTimeOffset?` `get; init` -- When the event was published, or null when the message doesn't say it.
- [TraceParent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#traceparent) : `string?` `get; init` -- The W3C `traceparent` the message carries, or null.
- [TraceState](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#tracestate) : `string?` `get; init` -- The W3C `tracestate` that goes with [IncomingEvent.TraceParent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#traceparent), or null.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#clone) : [IncomingEvent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(IncomingEvent?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#equals-incomingevent) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(IncomingEvent?, IncomingEvent?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#op-equality-incomingevent-incomingevent) : `bool` `static`
- [op_Inequality(IncomingEvent?, IncomingEvent?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#op-inequality-incomingevent-incomingevent) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/incomingevent/methods.md#tostring) : `string` -- Returns a string that represents the current object.
