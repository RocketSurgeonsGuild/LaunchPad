# ReceivedEventServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/eventing/src/Events.Consumers/ReceivedEventServiceCollectionExtensions.cs)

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

- [AddReceivedEvent(IServiceCollection)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions/methods.md#addreceivedevent-iservicecollection) : `IServiceCollection` `extension` -- Registers the validator of a received request, which validates its event, what rejects an invalid one, and the `Foundation.IDeliveries` that tells a delivered event from one that something else sends. The `Add{Host}` LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.
