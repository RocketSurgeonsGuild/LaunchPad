# EventPublishOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Producers/EventPublishOptions.cs)

How one event is published. There are no settings yet: the parameter is there so that a later version can add some, such as a session or a delay, without changing [IEventPublisher](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), which applications implement and mock.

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

- [EventPublishOptions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/eventpublishoptions/constructors.md#constructor)
