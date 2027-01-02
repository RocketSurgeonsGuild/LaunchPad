# PublishedEvent<TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.md)
- Type: [PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md)
- Kind: `Properties`
- Members: `6`

One publish or push of an event, as every event host gets it.

<a id="event"></a>

## Event

- Name: `Event`
- Modifiers: `get; init`
- Returns: `TEvent`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/PublishedEvent.cs)

The event.

```csharp
public TEvent Event { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/PublishedEvent.cs)

The ID of this publish or push, the same on every event host that gets it, so a receiver can tell that it has seen it before. A version 7 UUID, which sorts by the time it was made.

```csharp
public string Id { get; init; }
```

<a id="options"></a>

## Options

- Name: `Options`
- Modifiers: `nullable` `get; init`
- Returns: [EventPublishOptions?](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/eventpublishoptions.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/PublishedEvent.cs)

The object the application passed to its publish, or null when it passed none or pushed the event. An outbox that sends the event later has to keep what it needs of it.

```csharp
public EventPublishOptions? Options { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `get; init`
- Returns: `DateTimeOffset`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/PublishedEvent.cs)

When the event was published, in UTC.

```csharp
public DateTimeOffset Time { get; init; }
```

<a id="traceparent"></a>

## TraceParent

- Name: `TraceParent`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/PublishedEvent.cs)

The trace the event was published in, as a W3C `traceparent`, or null when there was none. A transport that has a place for it sends it with the event, so that what a receiver does belongs to the same trace.

```csharp
public string? TraceParent { get; init; }
```

<a id="tracestate"></a>

## TraceState

- Name: `TraceState`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/PublishedEvent.cs)

The W3C `tracestate` that goes with `PublishedEvent`1.TraceParent`, or null.

```csharp
public string? TraceState { get; init; }
```
