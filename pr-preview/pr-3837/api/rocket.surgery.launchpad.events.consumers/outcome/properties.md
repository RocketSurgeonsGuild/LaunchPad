# Outcome Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/outcome.md)
- Kind: `Properties`
- Members: `1`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/retry.md), but for a refusal, which means [Reject](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/reject.md) ( [RejectReasons.Refused](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#refused)).

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3837-merge.Sha.5a342e3c4802c064c5c717d0a5a555ec2b462d03/eventing/src/Events.Consumers/Outcome.cs#L8-L9)

```csharp
public object? Value { get; }
```
