# IEventPublisher

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers/IEventPublisher.cs)

Publishes events to other services: types marked `[Event]` that say something happened. One publish sends the event over every event host over a broker (Azure Service Bus) that lists it with `[Sends<T>]`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventPublisher
{
    // ...
}
```

## Remarks

The publisher is a scoped service. A singleton, such as a background service, creates a scope to publish.

The event is kept with the changes of the event host's `DbContext`: publish before `SaveChangesAsync`, which saves both. The event is sent once they are committed, and never when they are rolled back.

Clients connected over server-sent events or SignalR get what is pushed with [IEventPusher](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ieventpusher.md), and not what is published.

## Methods

- [PublishAsync(TEvent, EventPublishOptions?, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ieventpublisher/methods.md#publishasync-tevent-eventpublishoptions-cancellationtoken) : `ValueTask` `abstract` -- Publishes an event to every event host over a broker that lists `TEvent`. An event no such host lists goes nowhere.
