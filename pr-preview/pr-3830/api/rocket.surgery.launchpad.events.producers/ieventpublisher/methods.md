# IEventPublisher Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IEventPublisher](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md)
- Kind: `Methods`
- Members: `1`

Publishes events: plain types that say something happened. One publish sends the event over every event host that lists it with `[Sends<T>]`.

<a id="publishasync"></a>
<a id="publishasync-tevent-eventpublishoptions-cancellationtoken"></a>

## PublishAsync(TEvent, EventPublishOptions?, CancellationToken)

- Name: `PublishAsync(TEvent, EventPublishOptions?, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Publishes an event to every event host that lists `TEvent`. An event no host lists goes nowhere.

```csharp
public interface IEventPublisher
{
    public abstract ValueTask PublishAsync<TEvent>(
        TEvent @event,
        EventPublishOptions? options = null,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `event` (`TEvent`)
  The event.
- `options` ([EventPublishOptions?](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers/eventpublishoptions.md)) `optional`
  How this one event is published, or null for the defaults. There is nothing to set yet.
- `cancellationToken` (`CancellationToken`) `optional`
  Stops publishing: the hosts that have not taken the event yet don't get it.

## Returns

`ValueTask` -- A task that completes when every host has taken the event or waits for the commit, not when its clients have received it.

## Exceptions

- `AggregateException` -- Several hosts could not take the event. One host's exception is thrown as it is. The other hosts still got it, but nothing is pushed to clients when the outbox could not keep it. A push that fails after a commit is logged instead.
- `TimeoutException` -- An event host did not push the event to its clients in time, outside of a transaction.

## Remarks

The type argument decides which hosts get the event, not the type of the value: the `Landed` case of a listed union `Outcome` is published with `PublishAsync<Outcome>(new Landed(...))`.

Once what happened is saved, publish it without a cancellation token: a request's is cancelled when its caller disconnects, and the event would then be lost to every client.
