# IEventPublisher

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Producers/IEventPublisher.cs)

Publishes events: plain types that say something happened. One publish sends the event over every event host that lists it with `[Sends<T>]`.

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

An event host over a broker (Azure Service Bus) keeps the event with the changes of its `DbContext`: publish before `SaveChangesAsync`, which saves both. The event is sent once they are committed, and never when they are rolled back.

An event host over a client transport (server-sent events, SignalR) pushes the event to the clients that are connected. When a broker's host lists the event too, that is once those changes are committed, and never when they are rolled back. Otherwise it is after the commit of the transaction that is open on a `DbContext` with an outbox, and at once when there is none. A push is not kept anywhere: it is lost if the process dies right after the commit.

## Methods

- [PublishAsync(TEvent, EventPublishOptions?, CancellationToken)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/ieventpublisher/methods.md#publishasync-tevent-eventpublishoptions-cancellationtoken) : `ValueTask` `abstract` -- Publishes an event to every event host that lists `TEvent`. An event no host lists goes nowhere.
