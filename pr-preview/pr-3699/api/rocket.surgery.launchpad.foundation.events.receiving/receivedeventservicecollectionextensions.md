# ReceivedEventServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3699/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Version: `2.0.1-pr.1517`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3699-merge.Sha.c2a8ef314b2830aed92718f7a9e90896a44a485c/src/Foundation.Events.Receiving/ReceivedEventServiceCollectionExtensions.cs)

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

- [AddReceivedEvent(IServiceCollection)](/LaunchPad/pr-preview/pr-3699/api/rocket.surgery.launchpad.foundation.events.receiving/receivedeventservicecollectionextensions/methods.md#addreceivedevent-iservicecollection) : `IServiceCollection` `extension` -- Registers the validator of a received request, which validates its event, and what rejects an invalid one. The `Add{Host}` LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.
