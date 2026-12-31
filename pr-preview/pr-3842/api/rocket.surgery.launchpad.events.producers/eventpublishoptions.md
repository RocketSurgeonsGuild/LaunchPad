# EventPublishOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Producers/EventPublishOptions.cs)

How one event is published. There are no settings yet: the parameter is there so that a later version can add some, such as a session or a delay, without changing [IEventPublisher](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), which applications implement and mock.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventPublishOptions
{
    // ...
}
```

## Remarks

Every outbox, and every transport that pushes to connected clients, gets the object the application passed, as `PublishedEvent`1.Options`. A push can still read it after the publish, so don't change it then. One object can be used for many events.

## Constructors

- [EventPublishOptions](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers/eventpublishoptions/constructors.md#constructor)
