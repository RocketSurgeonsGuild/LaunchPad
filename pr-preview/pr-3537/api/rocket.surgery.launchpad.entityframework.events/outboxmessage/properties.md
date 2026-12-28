# OutboxMessage Properties

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [OutboxMessage](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage.md)
- Kind: `Properties`
- Members: `10`

An event in the outbox: a row that is saved with the application's changes, and deleted once the event is sent.

<a id="content"></a>

## Content

- Name: `Content`
- Modifiers: `get; init`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The event as JSON, in UTF-8.

```csharp
public byte[] Content { get; init; }
```

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The full name of the event host that lists the event.

```csharp
public string EventHost { get; init; }
```

<a id="eventid"></a>

## EventId

- Name: `EventId`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The ID of the publish, which every receiver of the event gets.

```csharp
public string EventId { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```

<a id="refusedat"></a>

## RefusedAt

- Name: `RefusedAt`
- Modifiers: `nullable` `get; init`
- Returns: `DateTimeOffset?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

When the broker refused the event itself, by the database's clock, or null. A refused event stays in the table and is not sent again until this is set back to null.

```csharp
public DateTimeOffset? RefusedAt { get; init; }
```

<a id="refusedreason"></a>

## RefusedReason

- Name: `RefusedReason`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

Why the broker refused the event, or null.

```csharp
public string? RefusedReason { get; init; }
```

<a id="sequence"></a>

## Sequence

- Name: `Sequence`
- Modifiers: `get; init`
- Returns: `long`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The row's key, which the database gives it. Events are sent in this order, which is not a promise: a transaction that commits late has a lower number than one that was sent already.

```csharp
public long Sequence { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `get; init`
- Returns: `DateTimeOffset`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

When the event was published, in UTC, by the clock of the instance that published it. Nothing is decided by it.

```csharp
public DateTimeOffset Time { get; init; }
```

<a id="traceparent"></a>

## TraceParent

- Name: `TraceParent`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The W3C `traceparent` of the publish, or null when it was part of no trace.

```csharp
public string? TraceParent { get; init; }
```

<a id="tracestate"></a>

## TraceState

- Name: `TraceState`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxMessage.cs)

The W3C `tracestate` that goes with [OutboxMessage.TraceParent](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage/properties.md#traceparent), or null.

```csharp
public string? TraceState { get; init; }
```
