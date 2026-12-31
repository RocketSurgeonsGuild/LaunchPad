# EventCommit Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventCommit](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.events.producers/eventcommit.md)
- Kind: `Methods`
- Members: `1`

What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.Committed](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.events.producers/eventcommit/methods.md#committed). When they are rolled back or never saved it says nothing, and nothing is pushed.

<a id="committed"></a>

## Committed

- Name: `Committed`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3835-merge.Sha.afdea995bfa47550e44fe847a05862ce341c3465/eventing/src/Events.Producers/EventCommit.cs#L37-L38)

Says that the changes are committed, which has every event host push the event in the background. Only the first call does anything, so a commit that is reported twice pushes once.

```csharp
public sealed class EventCommit
{
    public void Committed()
    {
        // ...
    }
}
```

## Remarks

It doesn't wait for a push and never throws, as the commit can't be undone, so it can be called with a database connection open. A push that fails is logged, and marks the span of its event host as failed; so does one that takes longer than ten seconds. For the events of one transaction call it in the order they were published, which is the order each host pushes them in.
