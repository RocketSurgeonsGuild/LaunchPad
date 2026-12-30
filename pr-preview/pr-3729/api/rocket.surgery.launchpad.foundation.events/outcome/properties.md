# Outcome Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/outcome.md)
- Kind: `Properties`
- Members: `1`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.events/retry.md).

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/Foundation.Events/Outcome.cs#L7-L8)

```csharp
public object? Value { get; }
```
