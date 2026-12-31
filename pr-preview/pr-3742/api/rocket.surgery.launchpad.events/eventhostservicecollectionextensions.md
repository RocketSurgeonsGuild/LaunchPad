# EventHostServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1696`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/eventing/src/Events/EventHostServiceCollectionExtensions.cs)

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

- [AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata) : `IServiceCollection` `extension` -- Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The `Add{Host}` of every event host calls it. A host that is added already is not added again.
