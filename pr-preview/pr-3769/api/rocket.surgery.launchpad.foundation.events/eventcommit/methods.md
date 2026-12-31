# EventCommit Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventCommit](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/eventcommit.md)
- Kind: `Methods`
- Members: `2`

What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.CommittedAsync](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#committedasync). When they are rolled back or never saved it says nothing, and nothing is pushed.

<a id="allcommittedasync"></a>
<a id="allcommittedasync-ienumerable-eventcommit"></a>

## AllCommittedAsync(IEnumerable<EventCommit>)

- Name: `AllCommittedAsync(IEnumerable<EventCommit>)`
- Modifiers: `static`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3769-merge.Sha.e445a023880981bae25a43cb93e02a874eafa533/eventing/src/Foundation.Events/EventCommit.cs#L47-L50)

Says that the changes of several events are committed, as [EventCommit.CommittedAsync](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#committedasync) does for one. They are pushed one after the other, and what isn't pushed ten seconds later is given up, so that a commit with many events doesn't wait longer than one with a single event.

```csharp
public sealed class EventCommit
{
    public static ValueTask AllCommittedAsync(
        IEnumerable<EventCommit> commits)
    {
        // ...
    }
}
```

## Parameters

- `commits` ([IEnumerable<EventCommit>](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/eventcommit.md))
  The events of a transaction, in the order they were published.

## Returns

`ValueTask` -- A task that completes when every host has pushed the events, or was given up.

<a id="committedasync"></a>

## CommittedAsync

- Name: `CommittedAsync`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3769-merge.Sha.e445a023880981bae25a43cb93e02a874eafa533/eventing/src/Foundation.Events/EventCommit.cs#L36)

Says that the changes are committed, which pushes the event. Only the first call does anything, so a commit that is reported twice pushes once.

```csharp
public sealed class EventCommit
{
    public ValueTask CommittedAsync()
    {
        // ...
    }
}
```

## Returns

`ValueTask` -- A task that completes when every host has pushed the event, or was given up.

## Remarks

It never throws, as the commit can't be undone: a push that fails is logged, and marks the span of its event host as failed. It takes no cancellation token for the same reason, but gives up on a push that takes longer than ten seconds. For the events of one transaction use [EventCommit.AllCommittedAsync(IEnumerable<EventCommit>)](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/eventcommit/methods.md#allcommittedasync-ienumerable-eventcommit).
