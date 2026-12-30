# OutgoingEvent Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutgoingEvent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md)
- Kind: `Properties`
- Members: `6`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

<a id="content"></a>

## Content

- Name: `Content`
- Modifiers: `get; init`
- Returns: `ReadOnlyMemory<byte>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutgoingEvent.cs)

The event as JSON, in UTF-8.

```csharp
public ReadOnlyMemory<byte> Content { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutgoingEvent.cs)

The ID of the publish, the same each time the event is sent.

```csharp
public string Id { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutgoingEvent.cs)

The event's name on the wire.

```csharp
public string Name { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `get; init`
- Returns: `DateTimeOffset`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutgoingEvent.cs)

When the event was published, in UTC.

```csharp
public DateTimeOffset Time { get; init; }
```

<a id="traceparent"></a>

## TraceParent

- Name: `TraceParent`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutgoingEvent.cs)

The W3C `traceparent` of the publish, or null when it was part of no trace.

```csharp
public string? TraceParent { get; init; }
```

<a id="tracestate"></a>

## TraceState

- Name: `TraceState`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutgoingEvent.cs)

The W3C `tracestate` that goes with [OutgoingEvent.TraceParent](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outgoingevent/properties.md#traceparent), or null.

```csharp
public string? TraceState { get; init; }
```
