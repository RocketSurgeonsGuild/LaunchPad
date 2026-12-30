# EventCommit Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.events.md)
- Type: [EventCommit](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.events/eventcommit.md)
- Kind: `Properties`
- Members: `2`

What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.CommittedAsync](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.events/eventcommit/methods.md#committedasync). When they are rolled back or never saved it says nothing, and nothing is pushed.

<a id="eventid"></a>

## EventId

- Name: `EventId`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/eventing/src/Events/EventCommit.cs#L19)

The ID of the publish, for a log.

```csharp
public string EventId { get; }
```

<a id="eventtype"></a>

## EventType

- Name: `EventType`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/eventing/src/Events/EventCommit.cs#L24)

The type the event was published as, for a log.

```csharp
public Type EventType { get; }
```
