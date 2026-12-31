# EventPublisherServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1551`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers/EventPublisherServiceCollectionExtensions.cs)

Registers what an application publishes events with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventPublisherServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadEvents(IServiceCollection)](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/eventpublisherservicecollectionextensions/methods.md#addlaunchpadevents-iservicecollection) : `IServiceCollection` `extension` -- Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host that sends.
