# IEventTransaction

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1486`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.88c479221a2329208457a8ffb201b18fbe73f349/src/Foundation.Events/IEventTransaction.cs)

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

- [TryJoin(EventCommit)](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.foundation.events/ieventtransaction/methods.md#tryjoin-eventcommit) : `bool` `abstract` -- Makes an event wait for the transaction that is open now.
