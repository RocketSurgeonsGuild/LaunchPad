# IEventPublisher

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/eventing/src/Foundation.Events/IEventPublisher.cs)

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

- [PublishAsync(TEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events/ieventpublisher/methods.md#publishasync-tevent-cancellationtoken) : `ValueTask` `abstract` -- Publishes an event to every event host that lists `TEvent`. An event no host lists goes nowhere.
