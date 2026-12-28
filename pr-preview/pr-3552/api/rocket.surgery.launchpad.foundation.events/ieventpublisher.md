# IEventPublisher

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1481`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.937cd0d828b6f765016a96b8afe8fe4963f8720d/src/Foundation.Events/IEventPublisher.cs)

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

An event host over a client transport (server-sent events) pushes the event at once. A transaction that is still open when it is published can roll back after the event has gone out.

## Methods

- [PublishAsync(TEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events/ieventpublisher/methods.md#publishasync-tevent-cancellationtoken) : `ValueTask` `abstract` -- Publishes an event to every event host that lists `TEvent`. An event no host lists goes nowhere.
