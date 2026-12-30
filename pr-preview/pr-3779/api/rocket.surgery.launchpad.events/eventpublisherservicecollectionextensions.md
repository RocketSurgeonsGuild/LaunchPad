# EventPublisherServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1707`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/EventPublisherServiceCollectionExtensions.cs)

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

- [AddLaunchPadEvents(IServiceCollection)](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/eventpublisherservicecollectionextensions/methods.md#addlaunchpadevents-iservicecollection) : `IServiceCollection` `extension` -- Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host.
