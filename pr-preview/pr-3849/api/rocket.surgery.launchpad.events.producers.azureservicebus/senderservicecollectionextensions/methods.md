# SenderServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Type: [SenderServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/senderservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what the event hosts over Azure Service Bus send with.

<a id="addazureservicebussender"></a>
<a id="addazureservicebussender-iservicecollection"></a>

## AddAzureServiceBusSender(IServiceCollection)

- Name: `AddAzureServiceBusSender(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers.AzureServiceBus/SenderServiceCollectionExtensions.cs#L25-L29)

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
