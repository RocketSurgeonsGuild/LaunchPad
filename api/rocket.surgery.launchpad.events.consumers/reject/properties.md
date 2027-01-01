# Reject Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md)
- Kind: `Properties`
- Members: `2`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="description"></a>

## Description

- Name: `Description`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/eventing/src/Events.Consumers/Outcome.cs)

What else there is to say about it, which is kept with the message too.

```csharp
public string? Description { get; init; }
```

<a id="reason"></a>

## Reason

- Name: `Reason`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/eventing/src/Events.Consumers/Outcome.cs)

Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons.md).

```csharp
public string Reason { get; init; }
```
