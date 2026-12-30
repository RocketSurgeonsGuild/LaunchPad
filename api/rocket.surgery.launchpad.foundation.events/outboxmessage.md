# OutboxMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.685`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/Foundation.Events/OutboxMessage.cs)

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

It says nothing about where it is saved. An [IOutboxStore](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ioutboxstore.md) decides that, and can return a type derived from this one to know again where a message came from, such as the document that holds it.

## Constructors

- [OutboxMessage](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/constructors.md#constructor)

## Properties

- [Content](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#content) : `byte[]` `get; init` -- The event as JSON, in UTF-8.
- [EventHost](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#eventhost) : `string` `get; init` -- The full name of the event host that lists the event.
- [EventId](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#eventid) : `string` `get; init` -- The ID of the publish, which every receiver of the event gets. Two event hosts that list the same event have a message each, with the same ID.
- [EventName](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.
- [RefusedAt](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#refusedat) : `DateTime?` `get; init` -- When the broker refused the event itself, by the store's clock, or null. A refused event stays in the outbox and is not sent again until this is set back to null. In UTC.
- [RefusedReason](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#refusedreason) : `string?` `get; init` -- Why the broker refused the event, or null.
- [Sequence](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#sequence) : `long` `get; init` -- The message's place in its outbox, where the store gives it one. Events are sent in this order, which is not a promise: a transaction that commits late has a lower number than one that was sent already.
- [Time](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#time) : `DateTime` `get; init` -- When the event was published, in UTC, by the clock of the instance that published it. Nothing is decided by it.
- [TraceParent](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#traceparent) : `string?` `get; init` -- The W3C `traceparent` of the publish, or null when it was part of no trace.
- [TraceState](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#tracestate) : `string?` `get; init` -- The W3C `tracestate` that goes with [OutboxMessage.TraceParent](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#traceparent), or null.

## Methods

- [Create(PublishedEvent<TEvent>, string, string, JsonSerializerOptions)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage/methods.md#create-publishedevent-tevent-string-string-jsonserializeroptions) : [OutboxMessage](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxmessage.md) `static` -- Makes the message of a published event, with the event written as JSON. An `Events.IEventOutbox`1` calls it.
