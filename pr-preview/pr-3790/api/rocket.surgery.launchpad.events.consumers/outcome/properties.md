# Outcome Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers/outcome.md)
- Kind: `Properties`
- Members: `1`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers/retry.md).

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.c721c33efce040482b75e7ebe8b0b99a58bb717c/eventing/src/Events.Consumers/Outcome.cs#L7-L8)

```csharp
public object? Value { get; }
```
