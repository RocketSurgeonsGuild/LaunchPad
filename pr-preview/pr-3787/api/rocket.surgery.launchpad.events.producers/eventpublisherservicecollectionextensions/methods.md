# EventPublisherServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventPublisherServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/eventpublisherservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what an application publishes events with.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-iservicecollection"></a>

## AddLaunchPadEvents(IServiceCollection)

- Name: `AddLaunchPadEvents(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Producers/EventPublisherServiceCollectionExtensions.cs#L21-L29)

Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host that sends.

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
