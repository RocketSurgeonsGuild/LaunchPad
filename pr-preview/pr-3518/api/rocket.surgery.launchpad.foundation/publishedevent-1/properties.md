# PublishedEvent<TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation.md)
- Type: [PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/publishedevent-1.md)
- Kind: `Properties`
- Members: `3`

One publish of an event, as every transport gets it.

<a id="event"></a>

## Event

- Name: `Event`
- Modifiers: `get; init`
- Returns: `TEvent`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.db69ac69f45c913470419e0c319a000abcdd8573/src/Foundation/Events/PublishedEvent.cs)

The event.

```csharp
public TEvent Event { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.db69ac69f45c913470419e0c319a000abcdd8573/src/Foundation/Events/PublishedEvent.cs)

The ID of this publish, the same on every event host, so a receiver can tell that it has seen it before. A version 7 UUID, which sorts by the time it was made.

```csharp
public string Id { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `get; init`
- Returns: `DateTimeOffset`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.db69ac69f45c913470419e0c319a000abcdd8573/src/Foundation/Events/PublishedEvent.cs)

When the event was published, in UTC.

```csharp
public DateTimeOffset Time { get; init; }
```
