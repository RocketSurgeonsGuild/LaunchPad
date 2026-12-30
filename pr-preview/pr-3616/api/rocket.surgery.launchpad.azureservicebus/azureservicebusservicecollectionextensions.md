# AzureServiceBusServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3616/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1489`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3616-merge.Sha.f19ac406242f40f2206b04847219e51cef44ef9e/src/AzureServiceBus/AzureServiceBusServiceCollectionExtensions.cs)

Registers what the event hosts over Azure Service Bus send and receive with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public static class AzureServiceBusServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddAzureServiceBusSubscription(IServiceCollection, string, string, Func<IServiceProvider, IEventReceiver>)](/LaunchPad/pr-preview/pr-3616/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions/methods.md#addazureservicebussubscription-iservicecollection-string-string-func-iserviceprovider-ieventreceiver) : `IServiceCollection` `extension` -- Registers a subscription an event host receives an event from. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host receives. Adding a subscription again changes nothing.
- [AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/pr-preview/pr-3616/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) : `IServiceCollection` `extension` -- Registers a topic an event host sends to, and the application's connection to the namespace. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host lists. Adding a topic again changes nothing.
