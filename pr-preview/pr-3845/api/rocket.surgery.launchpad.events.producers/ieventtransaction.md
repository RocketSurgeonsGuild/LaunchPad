# IEventTransaction

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/eventing/src/Events.Producers/IEventTransaction.cs)

Knows whether the scope an event is published in has a transaction open, so that an event no outbox keeps, because only hosts over a client transport list it, still waits for the commit. A package for a database can register one, as a scoped service.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventTransaction
{
    // ...
}
```

## Remarks

It is not asked about an event an outbox keeps: the `Events.IEventOutbox`1` says itself when that is committed.

## Methods

- [TryJoin(EventCommit)](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.producers/ieventtransaction/methods.md#tryjoin-eventcommit) : `bool` `abstract` -- Makes an event wait for the transaction that is open now.
