# InboxMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/eventing/src/Events/InboxMessage.cs)

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention).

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

- [InboxMessage](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/constructors.md#constructor)

## Properties

- [EventId](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventid) : `string` `get; init` -- The ID of the event's publish.
- [EventName](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventname) : `string` `get; init` -- The event's name on the wire.
- [HandledAt](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#handledat) : `DateTime` `get; init` -- When its handler began, in UTC, by the clock of the instance that ran it. Only the retention depends on it, so that has to be far longer than their clocks can differ.
- [Key](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#key) : `byte[]` `get; init` -- What identifies the event, of which there is one row: the SHA-256 hash of [InboxMessage.Subscription](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#subscription), [InboxMessage.EventName](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventname), [InboxMessage.Source](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#source) and [InboxMessage.EventId](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#eventid).
- [Source](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#source) : `string?` `get; init` -- Which application published the event, or null when the message didn't say.
- [Subscription](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/properties.md#subscription) : `string` `get; init` -- The subscription the event was received from.

## Methods

- [Create(string, string, string?, string, DateTimeOffset)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage/methods.md#create-string-string-string-string-datetimeoffset) : [InboxMessage](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events/inboxmessage.md) `static` -- Makes the message of an event.
