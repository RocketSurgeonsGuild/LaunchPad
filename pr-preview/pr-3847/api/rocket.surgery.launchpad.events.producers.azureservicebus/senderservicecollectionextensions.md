# SenderServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-pr.1589`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Producers.AzureServiceBus/SenderServiceCollectionExtensions.cs)

Registers what the event hosts over Azure Service Bus send with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

public static class SenderServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddAzureServiceBusSender(IServiceCollection)](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.azureservicebus/senderservicecollectionextensions/methods.md#addazureservicebussender-iservicecollection) : `IServiceCollection` `extension` -- Registers the application's connection to the namespace, with which it sends. The `Add{Host}` LaunchPad's analyzer writes for a host that sends calls it. Calling it again changes nothing.
