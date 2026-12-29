# IEventTransaction

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.653`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ca8c1a08b4af8b6658684fe859ba9c4a78ea6062/src/Foundation.Events/IEventTransaction.cs)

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

- [TryJoin(EventCommit)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventtransaction/methods.md#tryjoin-eventcommit) : `bool` `abstract` -- Makes an event wait for the transaction that is open now.
