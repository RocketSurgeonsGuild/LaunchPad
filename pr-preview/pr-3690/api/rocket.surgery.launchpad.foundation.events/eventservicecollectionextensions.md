# EventServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1507`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3690-merge.Sha.216ce7ed068585fa753f9cb2b8c7cc1e8a08f9f5/src/Foundation.Events/EventServiceCollectionExtensions.cs)

Registers what an application publishes events with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events/eventservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata) : `IServiceCollection` `extension` -- Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The `Add{Host}` of every event host calls it. A host that is added already is not added again.
- [AddLaunchPadEvents(IServiceCollection)](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events/eventservicecollectionextensions/methods.md#addlaunchpadevents-iservicecollection) : `IServiceCollection` `extension` -- Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host.
