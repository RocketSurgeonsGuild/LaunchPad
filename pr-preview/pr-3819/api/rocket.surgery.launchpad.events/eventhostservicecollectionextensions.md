# EventHostServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events/EventHostServiceCollectionExtensions.cs)

Registers what an application's event hosts say of themselves.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventHostServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata) : `IServiceCollection` `extension` -- Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The `Add{Host}` of every event host calls it. A host that is added already is not added again.
