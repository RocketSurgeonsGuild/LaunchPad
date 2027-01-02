# EventHostServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.md)
- Type: [EventHostServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what an application's event hosts say of themselves.

<a id="addeventhost"></a>
<a id="addeventhost-iservicecollection-eventhostmetadata"></a>

## AddEventHost(IServiceCollection, EventHostMetadata)

- Name: `AddEventHost(IServiceCollection, EventHostMetadata)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events/EventHostServiceCollectionExtensions.cs#L23-L32)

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
- `host` ([EventHostMetadata](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events/eventhostmetadata.md))
  The event host.

## Returns

`IServiceCollection` -- The service collection.

## Remarks

It is registered as an instance, so a Joint can read which documents the application's hosts have before the application is built.
