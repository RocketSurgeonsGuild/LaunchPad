# EventHostMetadata Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventHostMetadata](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventhostmetadata.md)
- Kind: `Constructors`
- Members: `1`

What an event host sends. The endpoint an event host is mapped to carries it as metadata.

<a id="constructor"></a>
<a id="constructor-string-ireadonlylist-eventlisting"></a>

## EventHostMetadata(string, IReadOnlyList<EventListing>)

- Name: `Constructor(string, IReadOnlyList<EventListing>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.db69ac69f45c913470419e0c319a000abcdd8573/src/Foundation/Events/EventHostMetadata.cs#L9-L19)

What an event host sends. The endpoint an event host is mapped to carries it as metadata.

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
- `events` ([IReadOnlyList<EventListing>](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting.md))
  The events it lists, in the order it lists them.
