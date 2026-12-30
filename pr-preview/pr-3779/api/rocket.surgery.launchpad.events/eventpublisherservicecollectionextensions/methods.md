# EventPublisherServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.md)
- Type: [EventPublisherServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/eventpublisherservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what an application publishes events with.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-iservicecollection"></a>

## AddLaunchPadEvents(IServiceCollection)

- Name: `AddLaunchPadEvents(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/EventPublisherServiceCollectionExtensions.cs#L20-L25)

Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host.

```csharp
public static class EventPublisherServiceCollectionExtensions
{
    public static IServiceCollection AddLaunchPadEvents(
        this IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.

## Returns

`IServiceCollection` -- The service collection.
