# OutboxMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1460`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.c5e24821db863a0ba0e633b537e00bbe493df21a/src/EntityFramework.Events/OutboxMessage.cs)

An event in the outbox: a row that is saved with the application's changes, and deleted once the event is sent.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public sealed class OutboxMessage
{
    // ...
}
```

## Remarks

Its table is part of the application's own model and migrations. The attributes below are what the joint and [EventsModelBuilderExtensions.AddLaunchPadEvents(ModelBuilder)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions/methods.md#addlaunchpadevents-modelbuilder) configure, so `OnModelCreating` can change any of it, such as the table's name.

## Constructors

- [OutboxMessage](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/constructors.md#constructor)

## Properties

- [Content](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#content) : `byte[]` `get; init` -- The event as JSON, in UTF-8.
- [EventHost](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#eventhost) : `string` `get; init` -- The full name of the event host that lists the event.
- [EventId](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#eventid) : `string` `get; init` -- The ID of the publish, which every receiver of the event gets.
- [EventName](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.
- [RefusedAt](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#refusedat) : `DateTimeOffset?` `get; init` -- When the broker refused the event itself, by the database's clock, or null. A refused event stays in the table and is not sent again until this is set back to null.
- [RefusedReason](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#refusedreason) : `string?` `get; init` -- Why the broker refused the event, or null.
- [Sequence](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#sequence) : `long` `get; init` -- The row's key, which the database gives it. Events are sent in this order, which is not a promise: a transaction that commits late has a lower number than one that was sent already.
- [Time](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#time) : `DateTimeOffset` `get; init` -- When the event was published, in UTC, by the clock of the instance that published it. Nothing is decided by it.
- [TraceParent](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#traceparent) : `string?` `get; init` -- The W3C `traceparent` of the publish, or null when it was part of no trace.
- [TraceState](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#tracestate) : `string?` `get; init` -- The W3C `tracestate` that goes with [OutboxMessage.TraceParent](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#traceparent), or null.
