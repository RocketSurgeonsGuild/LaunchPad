# AzureServiceBusServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus.md)
- Type: [AzureServiceBusServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusservicecollectionextensions.md)
- Kind: `Methods`
- Members: `2`

Registers what the event hosts over Azure Service Bus send and receive with.

<a id="addazureservicebussubscription"></a>
<a id="addazureservicebussubscription-iservicecollection-string-string-func-iserviceprovider-ieventreceiver"></a>

## AddAzureServiceBusSubscription(IServiceCollection, string, string, Func<IServiceProvider, IEventReceiver>)

- Name: `AddAzureServiceBusSubscription(IServiceCollection, string, string, Func<IServiceProvider, IEventReceiver>)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.AzureServiceBus/AzureServiceBusServiceCollectionExtensions.cs#L47-L58)

Registers a subscription an event host receives an event from. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host receives. Adding a subscription again changes nothing.

```csharp
public static class AzureServiceBusServiceCollectionExtensions
{
    public static IServiceCollection AddAzureServiceBusSubscription(
        this IServiceCollection services,
        string topic,
        string subscription,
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
- `receiver` (`Func<IServiceProvider, IEventReceiver>`)
  Makes what handles the event. It is called once, when the application starts.

## Returns

`IServiceCollection` -- The service collection.

<a id="addazureservicebustopic"></a>
<a id="addazureservicebustopic-iservicecollection-string"></a>

## AddAzureServiceBusTopic(IServiceCollection, string)

- Name: `AddAzureServiceBusTopic(IServiceCollection, string)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.AzureServiceBus/AzureServiceBusServiceCollectionExtensions.cs#L25-L32)

Registers a topic an event host sends to, and the application's connection to the namespace. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host lists. Adding a topic again changes nothing.

```csharp
public static class AzureServiceBusServiceCollectionExtensions
{
    public static IServiceCollection AddAzureServiceBusTopic(
        this IServiceCollection services,
        string topic)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `topic` (`string`)
  The topic's name.

## Returns

`IServiceCollection` -- The service collection.
