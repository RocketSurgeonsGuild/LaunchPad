# EventCommit

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.685`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/Foundation.Events/EventCommit.cs)

What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.CommittedAsync](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#committedasync). When they are rolled back or never saved it says nothing, and nothing is pushed.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventCommit
{
    // ...
}
```

## Properties

- [EventId](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventcommit/properties.md#eventid) : `string` `get` -- The ID of the publish, for a log.
- [EventType](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventcommit/properties.md#eventtype) : `Type` `get` -- The type the event was published as, for a log.

## Methods

- [AllCommittedAsync(IEnumerable<EventCommit>)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#allcommittedasync-ienumerable-eventcommit) : `ValueTask` `static` -- Says that the changes of several events are committed, as [EventCommit.CommittedAsync](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#committedasync) does for one. They are pushed one after the other, and what isn't pushed ten seconds later is given up, so that a commit with many events doesn't wait longer than one with a single event.
- [CommittedAsync](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#committedasync) : `ValueTask` -- Says that the changes are committed, which pushes the event. Only the first call does anything, so a commit that is reported twice pushes once.
