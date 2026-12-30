# IEventReceiver

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1743`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3725-merge.Sha.7d439f35d1e8e492acbd7a6226b8143fc1418c43/eventing/src/Events/IEventReceiver.cs)

Hands each delivery of one event to its handler. A broker's transport calls it and settles the message as the outcome says. `Rocket.Surgery.LaunchPad.Events.Consumers` has the one that sends the event through Keryx.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventReceiver
{
    // ...
}
```

## Methods

- [ReceiveAsync(IncomingEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.events/ieventreceiver/methods.md#receiveasync-incomingevent-cancellationtoken) : `ValueTask<Outcome>` `abstract` -- Handles one delivery, in a service scope of its own.
