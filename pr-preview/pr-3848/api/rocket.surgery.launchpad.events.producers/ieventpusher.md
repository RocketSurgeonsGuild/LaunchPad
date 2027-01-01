# IEventPusher

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/IEventPusher.cs)

Pushes events to the clients that are connected now: types marked `[Event]`, over every event host for server-sent events or SignalR that lists the event with `[Sends<T>]`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventPusher
{
    // ...
}
```

## Remarks

An event goes out at once, whatever transaction is open, and can't be taken back: push it after the changes it is about are saved. It is kept nowhere, so a client that isn't connected doesn't get it.

It has nothing to do with [IEventPublisher](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), which keeps an event with the application's changes for the event hosts over a broker. An event for both is published and pushed.

The pusher is a singleton, so a background service can have it too.

## Methods

- [PushAsync(TEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventpusher/methods.md#pushasync-tevent-cancellationtoken) : `ValueTask` `abstract` -- Pushes an event to the clients of every event host that lists `TEvent`. An event no such host lists goes nowhere.
