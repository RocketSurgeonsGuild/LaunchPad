# IEventTransaction Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IEventTransaction](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.producers/ieventtransaction.md)
- Kind: `Methods`
- Members: `1`

Knows whether the scope an event is published in has a transaction open, so that an event no outbox keeps, because only hosts over a client transport list it, still waits for the commit. A package for a database can register one, as a scoped service.

<a id="tryjoin"></a>
<a id="tryjoin-eventcommit"></a>

## TryJoin(EventCommit)

- Name: `TryJoin(EventCommit)`
- Modifiers: `abstract`
- Returns: `bool`

Makes an event wait for the transaction that is open now.

```csharp
public interface IEventTransaction
{
    public abstract bool TryJoin(
        EventCommit commit)
    {
        // ...
    }
}
```

## Parameters

- `commit` ([EventCommit](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.producers/eventcommit.md))
  What to call once the transaction is committed, and never when it is rolled back.

## Returns

`bool` -- Whether there is a transaction to wait for. False when none is open, and the event is pushed at once.
