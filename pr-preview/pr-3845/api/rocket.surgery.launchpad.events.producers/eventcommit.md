# EventCommit

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/eventing/src/Events.Producers/EventCommit.cs)

What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.Committed](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers/eventcommit/methods.md#committed). When they are rolled back or never saved it says nothing, and nothing is pushed.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventCommit
{
    // ...
}
```

## Properties

- [EventId](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers/eventcommit/properties.md#eventid) : `string` `get` -- The ID of the publish, for a log.
- [EventType](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers/eventcommit/properties.md#eventtype) : `Type` `get` -- The type the event was published as, for a log.

## Methods

- [Committed](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers/eventcommit/methods.md#committed) -- Says that the changes are committed, which has every event host push the event in the background. Only the first call does anything, so a commit that is reported twice pushes once.
