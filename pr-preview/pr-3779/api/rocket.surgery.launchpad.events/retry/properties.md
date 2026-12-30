# Retry Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.md)
- Type: [Retry](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/retry.md)
- Kind: `Properties`
- Members: `2`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

<a id="delay"></a>

## Delay

- Name: `Delay`
- Modifiers: `nullable` `get; init`
- Returns: `TimeSpan?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/Outcome.cs)

How long to wait before that. Without one the wait grows with each delivery. A transport has a longest delay, and waits no longer than that.

```csharp
public TimeSpan? Delay { get; init; }
```

<a id="reason"></a>

## Reason

- Name: `Reason`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/Outcome.cs)

Why the event could not be handled, which is logged and kept with the message.

```csharp
public string? Reason { get; init; }
```
