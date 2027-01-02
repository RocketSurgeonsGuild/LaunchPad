# InboxContents Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxContents](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)
- Kind: `Properties`
- Members: `2`

What is in an inbox at one moment.

<a id="oldest"></a>

## Oldest

- Name: `Oldest`
- Modifiers: `nullable` `get; init`
- Returns: `DateTimeOffset?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers/InboxContents.cs)

When the one was handled that is remembered the longest, in UTC, or null when there is none.

```csharp
public DateTimeOffset? Oldest { get; init; }
```

<a id="remembered"></a>

## Remembered

- Name: `Remembered`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers/InboxContents.cs)

How many events are remembered as handled.

```csharp
public int Remembered { get; init; }
```
