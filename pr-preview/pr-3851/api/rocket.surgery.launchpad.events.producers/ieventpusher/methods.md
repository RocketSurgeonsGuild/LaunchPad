# IEventPusher Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IEventPusher](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers/ieventpusher.md)
- Kind: `Methods`
- Members: `1`

Pushes events to the clients that are connected now: types marked `[Event]`, over every event host for server-sent events or SignalR that lists the event with `[Sends<T>]`.

<a id="pushasync"></a>
<a id="pushasync-tevent-cancellationtoken"></a>

## PushAsync(TEvent, CancellationToken)

- Name: `PushAsync(TEvent, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Pushes an event to the clients of every event host that lists `TEvent`. An event no such host lists goes nowhere.

```csharp
public interface IEventPusher
{
    public abstract ValueTask PushAsync<TEvent>(
        TEvent @event,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `event` (`TEvent`)
  The event.
- `cancellationToken` (`CancellationToken`) `optional`
  Stops the push. A request's token is cancelled when its caller disconnects, and the event would then be lost to every client, so leave it out for what has happened already.

## Returns

`ValueTask` -- A task that completes when the event is on its way to the clients, not when they have received it.

## Exceptions

- `AggregateException` -- Several hosts could not push the event. One host's exception is thrown as it is. The clients of the other hosts still got it.

## Remarks

The type argument decides which hosts get the event, not the type of the value: the `Landed` case of a listed union `Outcome` is pushed with `PushAsync<Outcome>(new Landed(...))`.
