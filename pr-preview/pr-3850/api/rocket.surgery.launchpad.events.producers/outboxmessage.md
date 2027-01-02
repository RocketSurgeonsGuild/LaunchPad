# OutboxMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/OutboxMessage.cs)

An event in an outbox: it is saved with the application's changes, and deleted once the event is sent.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public class OutboxMessage
{
    // ...
}
```

## Remarks

It says nothing about where it is saved. An [IOutboxStore](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ioutboxstore.md) decides that, and can return a type derived from this one to know again where a message came from, such as the document that holds it.

## Constructors

- [OutboxMessage](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/constructors.md#constructor)

## Properties

- [Attempts](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#attempts) : `int` `get; init` -- How often the event could not be sent. Of the events of one name that wait for each other, only the first one's attempts count.
- [Content](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#content) : `byte[]` `get; init` -- The event as JSON, in UTF-8.
- [EventHost](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#eventhost) : `string` `get; init` -- The full name of the event host that lists the event.
- [EventId](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#eventid) : `string` `get; init` -- The ID of the publish, which every receiver of the event gets. Two event hosts that list the same event have a message each, with the same ID.
- [EventName](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.
- [RefusedAt](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat) : `DateTimeOffset?` `get; init` -- When the broker refused the event itself, by the store's clock, or null. A refused event stays in the outbox and is only sent again when the application says so ( [IRefusedEvents](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/irefusedevents.md)). In UTC.
- [RefusedReason](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason) : `string?` `get; init` -- Why the broker refused the event, or null.
- [ReportedAt](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#reportedat) : `DateTimeOffset?` `get; init` -- When it was logged as an error that the event can't be sent, by the store's clock, or null. It is logged once. In UTC.
- [Sequence](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#sequence) : `long` `get; init` -- The message's place in its outbox, where the store gives it one. Events are sent in this order, which is not a promise: a transaction that commits late has a lower number than one that was sent already.
- [Time](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#time) : `DateTimeOffset` `get; init` -- When the event was published, in UTC, by the clock of the instance that published it. It decides only when an event that can't be sent is reported ( [OutboxOptions.ReportAge](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#reportage)).
- [TraceParent](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#traceparent) : `string?` `get; init` -- The W3C `traceparent` of the publish, or null when it was part of no trace.
- [TraceState](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#tracestate) : `string?` `get; init` -- The W3C `tracestate` that goes with [OutboxMessage.TraceParent](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#traceparent), or null.

## Methods

- [Create(PublishedEvent<TEvent>, string, string, JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage/methods.md#create-publishedevent-tevent-string-string-jsonserializeroptions) : [OutboxMessage](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) `static` -- Makes the message of a published event, with the event written as JSON. An [IEventOutbox](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ieventoutbox.md) calls it.
