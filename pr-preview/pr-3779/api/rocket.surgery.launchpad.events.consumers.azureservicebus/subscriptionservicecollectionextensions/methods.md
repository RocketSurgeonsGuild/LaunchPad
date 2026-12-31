# SubscriptionServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [SubscriptionServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.consumers.azureservicebus/subscriptionservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what the event hosts over Azure Service Bus receive with.

<a id="addazureservicebussubscription"></a>
<a id="addazureservicebussubscription-iservicecollection-string-string-string-func-iserviceprovider-ieventreceiver"></a>

## AddAzureServiceBusSubscription(IServiceCollection, string, string, string, Func<IServiceProvider, IEventReceiver>)

- Name: `AddAzureServiceBusSubscription(IServiceCollection, string, string, string, Func<IServiceProvider, IEventReceiver>)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/eventing/src/Events.Consumers.AzureServiceBus/SubscriptionServiceCollectionExtensions.cs#L30-L43)

Registers a subscription an event host receives an event from. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host receives. Adding a subscription again changes nothing.

```csharp
public static class SubscriptionServiceCollectionExtensions
{
    public static IServiceCollection AddAzureServiceBusSubscription(
        this IServiceCollection services,
        string topic,
        string subscription,
        string eventHost,
        Func<IServiceProvider, IEventReceiver> receiver)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `topic` (`string`)
  The topic's name, which is the event's.
- `subscription` (`string`)
  The subscription's name.
- `eventHost` (`string`)
  The full name of the event host, which the metrics have.
- `receiver` (`Func<IServiceProvider, IEventReceiver>`)
  Makes what handles the event. It is called once, when the application starts.

## Returns

`IServiceCollection` -- The service collection.
