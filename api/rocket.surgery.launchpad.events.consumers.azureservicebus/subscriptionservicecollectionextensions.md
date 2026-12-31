# SubscriptionServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Version: `2.0.1-beta.717`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.cb15cc389be1b7cd43978a9e171744795ee126fe/eventing/src/Events.Consumers.AzureServiceBus/SubscriptionServiceCollectionExtensions.cs)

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

- [AddAzureServiceBusSubscription(IServiceCollection, string, string, string, Func<IServiceProvider, IEventReceiver>)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azureservicebus/subscriptionservicecollectionextensions/methods.md#addazureservicebussubscription-iservicecollection-string-string-string-func-iserviceprovider-ieventreceiver) : `IServiceCollection` `extension` -- Registers a subscription an event host receives an event from. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host receives. Adding a subscription again changes nothing.
