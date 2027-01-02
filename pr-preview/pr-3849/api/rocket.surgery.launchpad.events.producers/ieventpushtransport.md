# IEventPushTransport

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers/IEventPushTransport.cs)

Pushes the events of one event host to the clients that are connected to it. LaunchPad's analyzer registers one for each event host over a client transport, and [IEventPusher](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventpusher.md) calls it; an application calls that.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventPushTransport
{
    // ...
}
```

## Remarks

It is a singleton, and can be called for several events at once. It must not wait for a client: one that can't keep up doesn't get the event.

## Methods

- [CanPush](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventpushtransport/methods.md#canpush) : `bool` `abstract` -- Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.
- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventpushtransport/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Pushes an event to the clients that are connected now.
