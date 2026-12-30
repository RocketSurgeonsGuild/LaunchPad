# IncomingEvent Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IncomingEvent](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/incomingevent.md)
- Kind: `Properties`
- Members: `8`

One delivery of an event by a broker: its JSON, and what the message says about its publish.

<a id="content"></a>

## Content

- Name: `Content`
- Modifiers: `get; init`
- Returns: `ReadOnlyMemory<byte>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

The event as JSON, in UTF-8.

```csharp
public ReadOnlyMemory<byte> Content { get; init; }
```

<a id="deliverycount"></a>

## DeliveryCount

- Name: `DeliveryCount`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

How often the event was delivered to this subscription, this delivery included: 1 for the first.

```csharp
public int DeliveryCount { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

The ID of the publish, the same for every delivery of the event.

```csharp
public string Id { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

The event's name on the wire, or null when the message doesn't say it.

```csharp
public string? Name { get; init; }
```

<a id="source"></a>

## Source

- Name: `Source`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.

```csharp
public string? Source { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `nullable` `get; init`
- Returns: `DateTimeOffset?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

When the event was published, or null when the message doesn't say it.

```csharp
public DateTimeOffset? Time { get; init; }
```

<a id="traceparent"></a>

## TraceParent

- Name: `TraceParent`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

The W3C `traceparent` the message carries, or null.

```csharp
public string? TraceParent { get; init; }
```

<a id="tracestate"></a>

## TraceState

- Name: `TraceState`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/IncomingEvent.cs)

The W3C `tracestate` that goes with [IncomingEvent.TraceParent](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/incomingevent/properties.md#traceparent), or null.

```csharp
public string? TraceState { get; init; }
```
