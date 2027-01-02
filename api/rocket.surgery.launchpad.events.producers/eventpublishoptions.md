# EventPublishOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.754`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/eventing/src/Events.Producers/EventPublishOptions.cs)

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
