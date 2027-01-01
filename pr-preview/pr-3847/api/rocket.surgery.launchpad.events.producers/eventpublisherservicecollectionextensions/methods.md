# EventPublisherServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventPublisherServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/eventpublisherservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what an application publishes and pushes events with.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-iservicecollection"></a>

## AddLaunchPadEvents(IServiceCollection)

- Name: `AddLaunchPadEvents(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Producers/EventPublisherServiceCollectionExtensions.cs#L20-L27)

Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) and the [IEventPusher](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/ieventpusher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host that sends.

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
