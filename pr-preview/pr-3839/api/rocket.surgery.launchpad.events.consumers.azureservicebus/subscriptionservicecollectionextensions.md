# SubscriptionServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Version: `2.0.1-pr.1582`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.f587cb88c9d0a51d2188ec5125989538f0578830/eventing/src/Events.Consumers.AzureServiceBus/SubscriptionServiceCollectionExtensions.cs)

Registers what the event hosts over Azure Service Bus receive with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

public static class SubscriptionServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddAzureServiceBusSubscription(IServiceCollection, string, string, string, Func<IServiceProvider, IEventReceiver>)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers.azureservicebus/subscriptionservicecollectionextensions/methods.md#addazureservicebussubscription-iservicecollection-string-string-string-func-iserviceprovider-ieventreceiver) : `IServiceCollection` `extension` -- Registers a subscription an event host receives an event from. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host receives. Adding a subscription again changes nothing.
