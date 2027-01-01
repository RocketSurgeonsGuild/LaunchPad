# TopicServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Type: [TopicServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/topicservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what the event hosts over Azure Service Bus send with.

<a id="addazureservicebustopic"></a>
<a id="addazureservicebustopic-iservicecollection-string"></a>

## AddAzureServiceBusTopic(IServiceCollection, string)

- Name: `AddAzureServiceBusTopic(IServiceCollection, string)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/eventing/src/Events.Producers.AzureServiceBus/TopicServiceCollectionExtensions.cs#L26-L31)

Registers a topic an event host sends to, and the application's connection to the namespace. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host lists. Adding a topic again changes nothing.

```csharp
public static class TopicServiceCollectionExtensions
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
