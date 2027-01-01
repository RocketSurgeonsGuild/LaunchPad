# PublishedEvent<TEvent>

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Producers/PublishedEvent.cs)
- Implements: `IEquatable<PublishedEvent<TEvent>>`

One publish or push of an event, as every event host gets it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record PublishedEvent<TEvent>
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.PublishedEvent<TEvent>>
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TEvent` -- The event's type.

## Constructors

- [PublishedEvent](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/constructors.md#constructor)

## Properties

- [Event](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/properties.md#event) : `TEvent` `get; init` -- The event.
- [Id](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/properties.md#id) : `string` `get; init` -- The ID of this publish or push, the same on every event host that gets it, so a receiver can tell that it has seen it before. A version 7 UUID, which sorts by the time it was made.
- [Options](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/properties.md#options) : [EventPublishOptions?](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/eventpublishoptions.md) `get; init` -- The object the application passed to its publish, or null when it passed none or pushed the event. An outbox that sends the event later has to keep what it needs of it.
- [Time](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/properties.md#time) : `DateTimeOffset` `get; init` -- When the event was published, in UTC.
- [TraceParent](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/properties.md#traceparent) : `string?` `get; init` -- The trace the event was published in, as a W3C `traceparent`, or null when there was none. A transport that has a place for it sends it with the event, so that what a receiver does belongs to the same trace.
- [TraceState](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/properties.md#tracestate) : `string?` `get; init` -- The W3C `tracestate` that goes with `PublishedEvent`1.TraceParent`, or null.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#clone) : [PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#equals-publishedevent-tevent) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(PublishedEvent<TEvent>, PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#op-equality-publishedevent-tevent-publishedevent-tevent) : `bool` `static`
- [op_Inequality(PublishedEvent<TEvent>, PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#op-inequality-publishedevent-tevent-publishedevent-tevent) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/publishedevent-1/methods.md#tostring) : `string` -- Returns a string that represents the current object.
