# EventPublishOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.751`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.Producers/EventPublishOptions.cs)

How one event is published. There are no settings yet: the parameter is there so that a later version can add some, such as a session or a delay, without changing [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), which applications implement and mock.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventPublishOptions
{
    // ...
}
```

## Remarks

Every outbox gets the object the application passed, as `PublishedEvent`1.Options`. One object can be used for many events.

## Constructors

- [EventPublishOptions](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventpublishoptions/constructors.md#constructor)
