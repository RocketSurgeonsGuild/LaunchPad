# EventPublisherServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventPublisherServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventpublisherservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what an application publishes events with.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-iservicecollection"></a>

## AddLaunchPadEvents(IServiceCollection)

- Name: `AddLaunchPadEvents(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/EventPublisherServiceCollectionExtensions.cs#L20-L25)

Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host.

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
