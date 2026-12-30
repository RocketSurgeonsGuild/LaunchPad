# Outcome Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/outcome.md)
- Kind: `Properties`
- Members: `1`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md).

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events/Outcome.cs#L7-L8)

```csharp
public object? Value { get; }
```
