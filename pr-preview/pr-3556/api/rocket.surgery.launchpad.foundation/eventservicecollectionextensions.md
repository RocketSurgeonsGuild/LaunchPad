# EventServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3556/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1449`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3556-merge.Sha.f330128577c0e9f2f171db5515c11393635da9ab/src/Foundation/Events/EventServiceCollectionExtensions.cs)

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

- [AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3556/api/rocket.surgery.launchpad.foundation/eventservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata) : `IServiceCollection` `extension` -- Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The `Add{Host}` of every event host calls it. A host that is added already is not added again.
- [AddLaunchPadEvents(IServiceCollection)](/LaunchPad/pr-preview/pr-3556/api/rocket.surgery.launchpad.foundation/eventservicecollectionextensions/methods.md#addlaunchpadevents-iservicecollection) : `IServiceCollection` `extension` -- Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3556/api/rocket.surgery.launchpad.foundation/ieventpublisher.md). `EventsJoint` calls it in every LaunchPad application, and so does the `Add{Host}` of every event host.
