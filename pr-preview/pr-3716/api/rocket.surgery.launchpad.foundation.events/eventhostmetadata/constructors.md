# EventHostMetadata Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventHostMetadata](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata.md)
- Kind: `Constructors`
- Members: `1`

What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

<a id="constructor"></a>
<a id="constructor-string-ireadonlylist-eventlisting"></a>

## EventHostMetadata(string, IReadOnlyList<EventListing>)

- Name: `Constructor(string, IReadOnlyList<EventListing>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/EventHostMetadata.cs#L15-L25)

What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

```csharp
public sealed class EventHostMetadata
{
    public EventHostMetadata(
        string name,
        IReadOnlyList<EventListing> events)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string`)
  The name of the event host.
- `events` ([IReadOnlyList<EventListing>](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventlisting.md))
  The events it lists, in the order it lists them.

## Remarks

It is what the AsyncAPI documents are written from, and it names nothing of theirs: a transport describes itself with it, so that the package that writes the documents knows no transport. Every JSON text in it is an object.
