# PublishedEvent<TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.producers.md)
- Type: [PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md)
- Kind: `Properties`
- Members: `5`

One publish of an event, as every transport gets it.

<a id="event"></a>

## Event

- Name: `Event`
- Modifiers: `get; init`
- Returns: `TEvent`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.Producers/PublishedEvent.cs)

The event.

```csharp
public TEvent Event { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.Producers/PublishedEvent.cs)

The ID of this publish, the same on every event host, so a receiver can tell that it has seen it before. A version 7 UUID, which sorts by the time it was made.

```csharp
public string Id { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `get; init`
- Returns: `DateTimeOffset`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.Producers/PublishedEvent.cs)

When the event was published, in UTC.

```csharp
public DateTimeOffset Time { get; init; }
```

<a id="traceparent"></a>

## TraceParent

- Name: `TraceParent`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.Producers/PublishedEvent.cs)

The trace the event was published in, as a W3C `traceparent`, or null when there was none. A transport that has a place for it sends it with the event, so that what a receiver does belongs to the same trace.

```csharp
public string? TraceParent { get; init; }
```

<a id="tracestate"></a>

## TraceState

- Name: `TraceState`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.Producers/PublishedEvent.cs)

The W3C `tracestate` that goes with `PublishedEvent`1.TraceParent`, or null.

```csharp
public string? TraceState { get; init; }
```
