# IEventInbox<TRequest, TResponse> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventInbox<TRequest, TResponse>](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/ieventinbox-2.md)
- Kind: `Methods`
- Members: `1`

Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx host asks for it once the event is valid.

<a id="handleasync"></a>
<a id="handleasync-string-string-func-cancellationtoken-valuetask-tresponse-cancellationtoken"></a>

## HandleAsync(string, string?, Func<CancellationToken, ValueTask<TResponse>>, CancellationToken)

- Name: `HandleAsync(string, string?, Func<CancellationToken, ValueTask<TResponse>>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<TResponse>`

Runs the handler of an event in a transaction that records the event too, unless it is recorded already. The transaction is committed only when the handler answers [Done](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/done.md). After any other answer or an exception nothing of it is left, and the event can be delivered again.

```csharp
public interface IEventInbox<TRequest, TResponse>
{
    public abstract ValueTask<TResponse> IEventInbox<TRequest, HandleAsync(string eventId, string? source, Func<CancellationToken, ValueTask<TResponse>> handler, CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `eventId` (`string`)
  The ID of the event's publish.
- `source` (`string?`)
  Which application published it, or null when the message doesn't say.
- `handler` (`Func<CancellationToken, ValueTask<TResponse>>`)
  The rest of the pipeline. It is called once at most.
- `cancellationToken` (`CancellationToken`)
  Cancelled when the handler has to stop.

## Returns

`ValueTask<TResponse>` -- What the handler answered, or [Done](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.events/done.md) for an event that was handled before.
