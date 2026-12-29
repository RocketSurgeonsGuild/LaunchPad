# InboxMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1489`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3608-merge.Sha.94f1814e814a1d24dbab4419d90802ef78db43f3/src/Foundation.Events/InboxMessage.cs)

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public class InboxMessage
{
    // ...
}
```

## Remarks

It says nothing about where it is saved, as an [OutboxMessage](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/outboxmessage.md) doesn't.

## Constructors

- [InboxMessage](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/constructors.md#constructor)

## Properties

- [EventId](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#eventid) : `string` `get; init` -- The ID of the event's publish.
- [EventName](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.
- [HandledAt](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#handledat) : `DateTimeOffset` `get; init` -- When its handler began, in UTC, by the clock of the instance that ran it. Only the retention depends on it, so that has to be far longer than their clocks can differ.
- [Key](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#key) : `byte[]` `get; init` -- What identifies the event, of which there is one row: the SHA-256 hash of [InboxMessage.Subscription](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#subscription), [InboxMessage.EventName](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#eventname), [InboxMessage.Source](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#source) and [InboxMessage.EventId](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#eventid).
- [Source](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#source) : `string?` `get; init` -- Which application published the event, or null when the message didn't say.
- [Subscription](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#subscription) : `string` `get; init` -- The subscription the event was received from.

## Methods

- [Create(string, string, string?, string)](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage/methods.md#create-string-string-string-string) : [InboxMessage](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.foundation.events/inboxmessage.md) `static` -- Makes the message of an event.
