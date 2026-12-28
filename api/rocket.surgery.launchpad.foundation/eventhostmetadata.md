# EventHostMetadata

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.599`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Events/EventHostMetadata.cs)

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

- [EventHostMetadata(string, IReadOnlyList<EventListing>)](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventhostmetadata/constructors.md#constructor-string-ireadonlylist-eventlisting) -- What an event host sends. The endpoint an event host is mapped to carries it as metadata.

## Properties

- [Events](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventhostmetadata/properties.md#events) : [IReadOnlyList<EventListing>](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting.md) `get` -- The events the host lists, in the order it lists them.
- [Name](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventhostmetadata/properties.md#name) : `string` `get` -- The name of the event host.
