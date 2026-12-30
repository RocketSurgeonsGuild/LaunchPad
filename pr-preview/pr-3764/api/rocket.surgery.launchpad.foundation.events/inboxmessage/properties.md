# InboxMessage Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [InboxMessage](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/inboxmessage.md)
- Kind: `Properties`
- Members: `6`

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention).

<a id="eventid"></a>

## EventId

- Name: `EventId`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/InboxMessage.cs)

The ID of the event's publish.

```csharp
public string EventId { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/InboxMessage.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```

<a id="handledat"></a>

## HandledAt

- Name: `HandledAt`
- Modifiers: `get; init`
- Returns: `DateTime`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/InboxMessage.cs)

When its handler began, in UTC, by the clock of the instance that ran it. Only the retention depends on it, so that has to be far longer than their clocks can differ.

```csharp
public DateTime HandledAt { get; init; }
```

<a id="key"></a>

## Key

- Name: `Key`
- Modifiers: `get; init`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/InboxMessage.cs)

What identifies the event, of which there is one row: the SHA-256 hash of [InboxMessage.Subscription](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#subscription), [InboxMessage.EventName](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#eventname), [InboxMessage.Source](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#source) and [InboxMessage.EventId](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/inboxmessage/properties.md#eventid).

```csharp
public byte[] Key { get; init; }
```

## Remarks

An ID is unique for one source only, and one the broker gave for one subscription of one event. Other services decide how long an ID and a source are, which can be more than a database's index takes, and a database can compare text without regard to case. A hash has neither problem, and tells a source that is missing from an empty one.

<a id="source"></a>

## Source

- Name: `Source`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/InboxMessage.cs)

Which application published the event, or null when the message didn't say.

```csharp
public string? Source { get; init; }
```

<a id="subscription"></a>

## Subscription

- Name: `Subscription`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/InboxMessage.cs)

The subscription the event was received from.

```csharp
public string Subscription { get; init; }
```
