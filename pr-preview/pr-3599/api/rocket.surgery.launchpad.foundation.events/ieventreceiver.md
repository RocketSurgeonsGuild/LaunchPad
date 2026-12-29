# IEventReceiver

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1477`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3599-merge.Sha.d8f993159206a21e5d13c3e09cb36bda1ee0455b/src/Foundation.Events/IEventReceiver.cs)

Hands each delivery of one event to its handler. A broker's transport calls it and settles the message as the outcome says. `Rocket.Surgery.LaunchPad.Foundation.Events.Receiving` has the one that sends the event through Keryx.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventReceiver
{
    // ...
}
```

## Methods

- [ReceiveAsync(IncomingEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/ieventreceiver/methods.md#receiveasync-incomingevent-cancellationtoken) : `ValueTask<Outcome>` `abstract` -- Handles one delivery, in a service scope of its own.
