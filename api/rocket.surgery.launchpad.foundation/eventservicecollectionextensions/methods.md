# EventServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventservicecollectionextensions.md)
- Kind: `Methods`
- Members: `2`

Registers what an application publishes events with.

<a id="addeventhost"></a>
<a id="addeventhost-iservicecollection-eventhostmetadata"></a>

## AddEventHost(IServiceCollection, EventHostMetadata)

- Name: `AddEventHost(IServiceCollection, EventHostMetadata)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6e3d2aadc325bd9afb2e15d814d30d3e40cb86f8/src/Foundation/Events/EventServiceCollectionExtensions.cs#L40-L50)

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
- `host` ([EventHostMetadata](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventhostmetadata.md))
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6e3d2aadc325bd9afb2e15d814d30d3e40cb86f8/src/Foundation/Events/EventServiceCollectionExtensions.cs#L20-L25)

Adds the [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.foundation/ieventpublisher.md). `EventsJoint` calls it in every LaunchPad application, and so does the `Add{Host}` of every event host.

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
