# Retry Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Retry](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry.md)
- Kind: `Properties`
- Members: `2`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

<a id="delay"></a>

## Delay

- Name: `Delay`
- Modifiers: `nullable` `get; init`
- Returns: `TimeSpan?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Consumers/Outcome.cs)

How long to wait before that. Without one the wait grows with each delivery. A transport has a longest delay, and waits no longer than that.

```csharp
public TimeSpan? Delay { get; init; }
```

<a id="reason"></a>

## Reason

- Name: `Reason`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Consumers/Outcome.cs)

Why the event could not be handled, which is logged and kept with the message.

```csharp
public string? Reason { get; init; }
```
