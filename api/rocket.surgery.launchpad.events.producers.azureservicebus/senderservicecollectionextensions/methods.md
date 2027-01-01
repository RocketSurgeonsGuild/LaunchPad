# SenderServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Type: [SenderServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/senderservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what the event hosts over Azure Service Bus send with.

<a id="addazureservicebussender"></a>
<a id="addazureservicebussender-iservicecollection"></a>

## AddAzureServiceBusSender(IServiceCollection)

- Name: `AddAzureServiceBusSender(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.Producers.AzureServiceBus/SenderServiceCollectionExtensions.cs#L25-L29)

Registers the application's connection to the namespace, with which it sends. The `Add{Host}` LaunchPad's analyzer writes for a host that sends calls it. Calling it again changes nothing.

```csharp
public static class SenderServiceCollectionExtensions
{
    public static IServiceCollection AddAzureServiceBusSender(
        this IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.

## Returns

`IServiceCollection` -- The service collection.
