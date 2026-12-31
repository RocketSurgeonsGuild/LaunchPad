# OutboxMessage Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxMessage](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/outboxmessage.md)
- Kind: `Properties`
- Members: `10`

An event in an outbox: it is saved with the application's changes, and deleted once the event is sent.

<a id="content"></a>

## Content

- Name: `Content`
- Modifiers: `get; init`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The event as JSON, in UTF-8.

```csharp
public byte[] Content { get; init; }
```

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The full name of the event host that lists the event.

```csharp
public string EventHost { get; init; }
```

<a id="eventid"></a>

## EventId

- Name: `EventId`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The ID of the publish, which every receiver of the event gets. Two event hosts that list the same event have a message each, with the same ID.

```csharp
public string EventId { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```

<a id="refusedat"></a>

## RefusedAt

- Name: `RefusedAt`
- Modifiers: `nullable` `get; init`
- Returns: `DateTime?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

When the broker refused the event itself, by the store's clock, or null. A refused event stays in the outbox and is not sent again until this is set back to null. In UTC.

```csharp
public DateTime? RefusedAt { get; init; }
```

<a id="refusedreason"></a>

## RefusedReason

- Name: `RefusedReason`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

Why the broker refused the event, or null.

```csharp
public string? RefusedReason { get; init; }
```

<a id="sequence"></a>

## Sequence

- Name: `Sequence`
- Modifiers: `get; init`
- Returns: `long`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The message's place in its outbox, where the store gives it one. Events are sent in this order, which is not a promise: a transaction that commits late has a lower number than one that was sent already.

```csharp
public long Sequence { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `get; init`
- Returns: `DateTime`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

When the event was published, in UTC, by the clock of the instance that published it. Nothing is decided by it.

```csharp
public DateTime Time { get; init; }
```

<a id="traceparent"></a>

## TraceParent

- Name: `TraceParent`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The W3C `traceparent` of the publish, or null when it was part of no trace.

```csharp
public string? TraceParent { get; init; }
```

<a id="tracestate"></a>

## TraceState

- Name: `TraceState`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/OutboxMessage.cs)

The W3C `tracestate` that goes with [OutboxMessage.TraceParent](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/outboxmessage/properties.md#traceparent), or null.

```csharp
public string? TraceState { get; init; }
```
