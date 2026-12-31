# Reject Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Reject](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.consumers/reject.md)
- Kind: `Properties`
- Members: `2`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="description"></a>

## Description

- Name: `Description`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events.Consumers/Outcome.cs)

What else there is to say about it, which is kept with the message too.

```csharp
public string? Description { get; init; }
```

<a id="reason"></a>

## Reason

- Name: `Reason`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events.Consumers/Outcome.cs)

Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.consumers/rejectreasons.md).

```csharp
public string Reason { get; init; }
```
