# IEventReceiver

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-beta.745`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.b43e1339c104307cd1917a7a4e2d3c05a652d7fc/eventing/src/Events.Consumers/IEventReceiver.cs)

Hands each delivery of one event to its handler. A broker's transport calls it and settles the message as the outcome says. The one an event host gives it sends the event through Keryx.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventReceiver
{
    // ...
}
```

## Methods

- [ReceiveAsync(IncomingEvent, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/ieventreceiver/methods.md#receiveasync-incomingevent-cancellationtoken) : `ValueTask<Outcome>` `abstract` -- Handles one delivery, in a service scope of its own.
