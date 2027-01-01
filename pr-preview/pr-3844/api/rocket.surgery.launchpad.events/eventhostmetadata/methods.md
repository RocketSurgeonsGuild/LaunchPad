# EventHostMetadata Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.md)
- Type: [EventHostMetadata](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events/eventhostmetadata.md)
- Kind: `Methods`
- Members: `1`

What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

<a id="sends"></a>

## Sends

- Name: `Sends`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events/EventHostMetadata.cs#L90-L101)

Whether the host sends an event, which its outbox and what pushes to its clients ask for each event that is published.

```csharp
public sealed class EventHostMetadata
{
    public bool Sends<TEvent>()
    {
        // ...
    }
}
```

## Returns

`bool` -- Whether the host lists the type with `[Sends]`.

## Exceptions

- `InvalidOperationException` -- The type says another name than the host has for it, under which nobody would get it.
