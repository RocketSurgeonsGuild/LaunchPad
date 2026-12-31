# EventServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/eventservicecollectionextensions.md)
- Kind: `Methods`
- Members: `2`

Registers what an application publishes events with.

<a id="addeventhost"></a>
<a id="addeventhost-iservicecollection-eventhostmetadata"></a>

## AddEventHost(IServiceCollection, EventHostMetadata)

- Name: `AddEventHost(IServiceCollection, EventHostMetadata)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventServiceCollectionExtensions.cs#L40-L50)

Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The `Add{Host}` of every event host calls it. A host that is added already is not added again.

```csharp
public static class EventServiceCollectionExtensions
{
    public static IServiceCollection AddEventHost(
        this IServiceCollection services,
        EventHostMetadata host)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `host` ([EventHostMetadata](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata.md))
  The event host.

## Returns

`IServiceCollection` -- The service collection.

## Remarks

It is registered as an instance, so a Joint can read which documents the application's hosts have before the application is built.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-iservicecollection"></a>

## AddLaunchPadEvents(IServiceCollection)

- Name: `AddLaunchPadEvents(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventServiceCollectionExtensions.cs#L20-L25)

Adds the [IEventPublisher](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md). `EventsJoint` calls it in every application that references this package, and so does the `Add{Host}` of every event host.

```csharp
public static class EventServiceCollectionExtensions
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
