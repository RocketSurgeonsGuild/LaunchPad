# EventHostServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.md)
- Type: [EventHostServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what an application's event hosts say of themselves.

<a id="addeventhost"></a>
<a id="addeventhost-iservicecollection-eventhostmetadata"></a>

## AddEventHost(IServiceCollection, EventHostMetadata)

- Name: `AddEventHost(IServiceCollection, EventHostMetadata)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/eventing/src/Events/EventHostServiceCollectionExtensions.cs#L23-L33)

Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The `Add{Host}` of every event host calls it. A host that is added already is not added again.

```csharp
public static class EventHostServiceCollectionExtensions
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
- `host` ([EventHostMetadata](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events/eventhostmetadata.md))
  The event host.

## Returns

`IServiceCollection` -- The service collection.

## Remarks

It is registered as an instance, so a Joint can read which documents the application's hosts have before the application is built.
