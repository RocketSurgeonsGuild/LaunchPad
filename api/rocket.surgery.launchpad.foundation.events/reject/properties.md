# Reject Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Reject](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/reject.md)
- Kind: `Properties`
- Members: `2`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="description"></a>

## Description

- Name: `Description`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.12596222e99593cd12f9873a9bc09a285765273e/src/Foundation.Events/Outcome.cs)

What else there is to say about it, which is kept with the message too.

```csharp
public string? Description { get; init; }
```

<a id="reason"></a>

## Reason

- Name: `Reason`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.12596222e99593cd12f9873a9bc09a285765273e/src/Foundation.Events/Outcome.cs)

Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/rejectreasons.md).

```csharp
public string Reason { get; init; }
```
