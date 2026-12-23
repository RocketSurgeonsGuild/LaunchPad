# EventHostMetadata Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventHostMetadata](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventhostmetadata.md)
- Kind: `Properties`
- Members: `2`

What an event host sends. The endpoint an event host is mapped to carries it as metadata.

<a id="events"></a>

## Events

- Name: `Events`
- Modifiers: `get`
- Returns: [IReadOnlyList<EventListing>](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.a1e44b343780013c75eeb6c0b3d87ba2c43e22f2/src/Foundation/Events/EventHostMetadata.cs#L19)

The events the host lists, in the order it lists them.

```csharp
public IReadOnlyList<EventListing> Events { get; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.a1e44b343780013c75eeb6c0b3d87ba2c43e22f2/src/Foundation/Events/EventHostMetadata.cs#L14)

The name of the event host.

```csharp
public string Name { get; }
```
