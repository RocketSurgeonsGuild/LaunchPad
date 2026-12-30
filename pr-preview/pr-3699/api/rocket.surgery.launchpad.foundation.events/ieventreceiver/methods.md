# IEventReceiver Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3699/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventReceiver](/LaunchPad/pr-preview/pr-3699/api/rocket.surgery.launchpad.foundation.events/ieventreceiver.md)
- Kind: `Methods`
- Members: `1`

Hands each delivery of one event to its handler. A broker's transport calls it and settles the message as the outcome says. `Rocket.Surgery.LaunchPad.Foundation.Events.Receiving` has the one that sends the event through Keryx.

<a id="receiveasync"></a>
<a id="receiveasync-incomingevent-cancellationtoken"></a>

## ReceiveAsync(IncomingEvent, CancellationToken)

- Name: `ReceiveAsync(IncomingEvent, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<Outcome>`

Handles one delivery, in a service scope of its own.

```csharp
public interface IEventReceiver
{
    public abstract ValueTask<Outcome> ReceiveAsync(
        IncomingEvent incoming,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `incoming` ([IncomingEvent](/LaunchPad/pr-preview/pr-3699/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))
  The delivery.
- `cancellationToken` (`CancellationToken`)
  Cancelled when the message can no longer be settled, or the application can't wait any longer.

## Returns

`ValueTask<Outcome>` -- What becomes of the message. An exception means that it is delivered again.
