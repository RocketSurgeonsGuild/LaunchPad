# EventHostMetadata

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1459`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3538-merge.Sha.19daf0489b91c128382b98f83bc8e875db8e93c6/src/Foundation/Events/EventHostMetadata.cs)

What an event host sends. The endpoint an event host is mapped to carries it as metadata.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventHostMetadata
{
    // ...
}
```

## Constructors

- [EventHostMetadata(string, IReadOnlyList<EventListing>)](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation/eventhostmetadata/constructors.md#constructor-string-ireadonlylist-eventlisting) -- What an event host sends. The endpoint an event host is mapped to carries it as metadata.

## Properties

- [Events](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation/eventhostmetadata/properties.md#events) : [IReadOnlyList<EventListing>](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation/eventlisting.md) `get` -- The events the host lists, in the order it lists them.
- [Name](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation/eventhostmetadata/properties.md#name) : `string` `get` -- The name of the event host.
