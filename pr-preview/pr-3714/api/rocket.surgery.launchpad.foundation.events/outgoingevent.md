# OutgoingEvent

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1655`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.3082c7062c1bd79b5c4ccd6ef5d5cfc49a5e190d/eventing/src/Foundation.Events/OutgoingEvent.cs)
- Implements: `IEquatable<OutgoingEvent>`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record OutgoingEvent
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.OutgoingEvent>
{
    // ...
}
```

## Constructors

- [OutgoingEvent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/constructors.md#constructor)

## Properties

- [Content](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#content) : `ReadOnlyMemory<byte>` `get; init` -- The event as JSON, in UTF-8.
- [Id](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#id) : `string` `get; init` -- The ID of the publish, the same each time the event is sent.
- [Name](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#name) : `string` `get; init` -- The event's name on the wire.
- [Time](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#time) : `DateTimeOffset` `get; init` -- When the event was published, in UTC.
- [TraceParent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#traceparent) : `string?` `get; init` -- The W3C `traceparent` of the publish, or null when it was part of no trace.
- [TraceState](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#tracestate) : `string?` `get; init` -- The W3C `tracestate` that goes with [OutgoingEvent.TraceParent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#traceparent), or null.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#clone) : [OutgoingEvent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(OutgoingEvent?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#equals-outgoingevent) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(OutgoingEvent?, OutgoingEvent?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#op-equality-outgoingevent-outgoingevent) : `bool` `static`
- [op_Inequality(OutgoingEvent?, OutgoingEvent?)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#op-inequality-outgoingevent-outgoingevent) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/methods.md#tostring) : `string` -- Returns a string that represents the current object.
