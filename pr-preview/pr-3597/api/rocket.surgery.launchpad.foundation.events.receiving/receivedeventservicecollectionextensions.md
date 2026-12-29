# ReceivedEventServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Version: `2.0.1-pr.1478`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3597-merge.Sha.1c6eabbafdb77a6aa652d5894e68fda736509b57/src/Foundation.Events.Receiving/ReceivedEventServiceCollectionExtensions.cs)

Registers what validates the events an application receives.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class ReceivedEventServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddReceivedEvent(IServiceCollection)](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.events.receiving/receivedeventservicecollectionextensions/methods.md#addreceivedevent-iservicecollection) : `IServiceCollection` `extension` -- Registers the validator of a received request, which validates its event, and what rejects an invalid one. The `Add{Host}` LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.
