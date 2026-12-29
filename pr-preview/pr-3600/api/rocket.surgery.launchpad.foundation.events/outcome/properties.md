# Outcome Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events/outcome.md)
- Kind: `Properties`
- Members: `1`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events/retry.md).

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3600-merge.Sha.9a30cc8ff367ee4fda3a5a7e1565f3bc02167b2e/src/Foundation.Events/Outcome.cs#L7-L8)

```csharp
public object? Value { get; }
```
