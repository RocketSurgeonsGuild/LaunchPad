# IEventInbox<TRequest> Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [IEventInbox<TRequest>](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/ieventinbox-1.md)
- Kind: `Methods`
- Members: `1`

Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx host asks for it once the event is valid.

<a id="handleasync"></a>
<a id="handleasync-ireceivedevent-func-cancellationtoken-valuetask-outcome-cancellationtoken"></a>

## HandleAsync(IReceivedEvent, Func<CancellationToken, ValueTask<Outcome>>, CancellationToken)

- Name: `HandleAsync(IReceivedEvent, Func<CancellationToken, ValueTask<Outcome>>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<Outcome>`

Runs the handler of an event in a transaction that records the event too, unless it is recorded already. The transaction is committed only when the handler answers [Done](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/done.md). After any other answer or an exception nothing of it is left, and the event can be delivered again.

```csharp
public interface IEventInbox<TRequest>
{
    public abstract ValueTask<Outcome> HandleAsync(
        IReceivedEvent received,
        Func<CancellationToken, ValueTask<Outcome>> handler,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `received` ([IReceivedEvent](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/ireceivedevent.md))
  The event, as the broker delivered it. Its [IReceivedEvent.Id](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#id) and [IReceivedEvent.Source](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#source) tell it from others.
- `handler` (`Func<CancellationToken, ValueTask<Outcome>>`)
  The rest of the pipeline. It is called once at most.
- `cancellationToken` (`CancellationToken`)
  Cancelled when the handler has to stop.

## Returns

`ValueTask<Outcome>` -- What the handler answered, or [Done](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/done.md) for an event that was handled before.
