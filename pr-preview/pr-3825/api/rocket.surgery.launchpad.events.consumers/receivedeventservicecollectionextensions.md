# ReceivedEventServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/eventing/src/Events.Consumers/ReceivedEventServiceCollectionExtensions.cs)

Registers what validates the events an application receives, and what says that one was delivered.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class ReceivedEventServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddReceivedEvent(IServiceCollection)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions/methods.md#addreceivedevent-iservicecollection) : `IServiceCollection` `extension` -- Registers the validator of a received request, which validates its event, what rejects an invalid one, and the `Foundation.IDeliveries` that tells a delivered event from one that something else sends. The `Add{Host}` LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.
