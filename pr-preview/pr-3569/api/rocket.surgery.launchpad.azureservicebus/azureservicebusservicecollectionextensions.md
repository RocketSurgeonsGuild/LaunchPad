# AzureServiceBusServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1459`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3569-merge.Sha.b7140f03c27c2412d81ba635c550cd72de749e93/src/AzureServiceBus/AzureServiceBusServiceCollectionExtensions.cs)

Registers what the event hosts over Azure Service Bus send with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public static class AzureServiceBusServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) : `IServiceCollection` `extension` -- Registers a topic an event host sends to, and the application's connection to the namespace. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host lists. Adding a topic again changes nothing.
