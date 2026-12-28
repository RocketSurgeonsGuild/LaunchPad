# AzureServiceBusServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [AzureServiceBusServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what the event hosts over Azure Service Bus send with.

<a id="addazureservicebustopic"></a>
<a id="addazureservicebustopic-iservicecollection-string"></a>

## AddAzureServiceBusTopic(IServiceCollection, string)

- Name: `AddAzureServiceBusTopic(IServiceCollection, string)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.37ea04c26bb2325cabfb67a55260920f744eec9f/src/AzureServiceBus/AzureServiceBusServiceCollectionExtensions.cs#L25-L32)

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
