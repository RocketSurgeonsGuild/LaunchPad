# EventCommit Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventCommit](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events/eventcommit.md)
- Kind: `Properties`
- Members: `2`

What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.CommittedAsync](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#committedasync). When they are rolled back or never saved it says nothing, and nothing is pushed.

<a id="eventid"></a>

## EventId

- Name: `EventId`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/eventing/src/Foundation.Events/EventCommit.cs#L19)

The ID of the publish, for a log.

```csharp
public string EventId { get; }
```

<a id="eventtype"></a>

## EventType

- Name: `EventType`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/eventing/src/Foundation.Events/EventCommit.cs#L24)

The type the event was published as, for a log.

```csharp
public Type EventType { get; }
```
