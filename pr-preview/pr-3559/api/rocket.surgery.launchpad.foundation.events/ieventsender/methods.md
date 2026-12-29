# IEventSender Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3559/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventSender](/LaunchPad/pr-preview/pr-3559/api/rocket.surgery.launchpad.foundation.events/ieventsender.md)
- Kind: `Methods`
- Members: `1`

Sends one event of one event host to a broker. A transport implements it, and an outbox calls it for the events that are committed.

<a id="sendasync"></a>
<a id="sendasync-ireadonlylist-outgoingevent-cancellationtoken"></a>

## SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)

- Name: `SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<int>`

Sends as many of the events as one request to the broker can hold, from the first one on.

```csharp
public interface IEventSender
{
    public abstract ValueTask<int> SendAsync(
        IReadOnlyList<OutgoingEvent> events,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `events` ([IReadOnlyList<OutgoingEvent>](/LaunchPad/pr-preview/pr-3559/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))
  The events, at least one, in the order they were saved. They all have the same name.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`ValueTask<int>` -- How many events the broker has taken, counted from the first; at least one.

## Exceptions

- [EventRefusedException](/LaunchPad/pr-preview/pr-3559/api/rocket.surgery.launchpad.foundation.events/eventrefusedexception.md) -- The first event itself can't be sent, now or later. Any other exception says nothing about the event: the broker can't be reached or isn't set up for it, and the event has to be sent again.
