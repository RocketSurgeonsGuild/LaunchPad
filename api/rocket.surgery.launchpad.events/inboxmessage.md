# InboxMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-beta.745`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.b43e1339c104307cd1917a7a4e2d3c05a652d7fc/eventing/src/Events/InboxMessage.cs)

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class InboxMessage
{
    // ...
}
```

## Remarks

It says nothing about where it is saved, as an `OutboxMessage` doesn't.

## Constructors

- [InboxMessage](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/constructors.md#constructor)

## Properties

- [EventId](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventid) : `string` `get; init` -- The ID of the event's publish.
- [EventName](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.
- [HandledAt](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#handledat) : `DateTime` `get; init` -- When its handler began, in UTC, by the clock of the instance that ran it. Only the retention depends on it, so that has to be far longer than their clocks can differ.
- [Key](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#key) : `byte[]` `get; init` -- What identifies the event, of which there is one row: the SHA-256 hash of [InboxMessage.Subscription](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#subscription), [InboxMessage.EventName](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventname), [InboxMessage.Source](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#source) and [InboxMessage.EventId](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventid).
- [Source](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#source) : `string?` `get; init` -- Which application published the event, or null when the message didn't say.
- [Subscription](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#subscription) : `string` `get; init` -- The subscription the event was received from.

## Methods

- [Create(string, string, string?, string, DateTimeOffset)](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage/methods.md#create-string-string-string-string-datetimeoffset) : [InboxMessage](/LaunchPad/api/rocket.surgery.launchpad.events/inboxmessage.md) `static` -- Makes the message of an event.
