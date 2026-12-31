# IEventReceiver

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Consumers/IEventReceiver.cs)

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

- [ReceiveAsync(IncomingEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.consumers/ieventreceiver/methods.md#receiveasync-incomingevent-cancellationtoken) : `ValueTask<Outcome>` `abstract` -- Handles one delivery, in a service scope of its own.
