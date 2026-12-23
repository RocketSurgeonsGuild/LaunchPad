# IEventPublisher

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1429`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.a1e44b343780013c75eeb6c0b3d87ba2c43e22f2/src/Foundation/Events/IEventPublisher.cs)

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

Publishing sends the event at once. A transaction that is still open when it is called can roll back after the event has gone out.

## Methods

- [PublishAsync(TEvent, CancellationToken)](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/ieventpublisher/methods.md#publishasync-tevent-cancellationtoken) : `ValueTask` `abstract` -- Publishes an event to every event host that lists `TEvent`. An event no host lists goes nowhere.
