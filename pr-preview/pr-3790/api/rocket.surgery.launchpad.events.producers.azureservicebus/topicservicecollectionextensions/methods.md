# TopicServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Type: [TopicServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.producers.azureservicebus/topicservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what the event hosts over Azure Service Bus send with.

<a id="addazureservicebustopic"></a>
<a id="addazureservicebustopic-iservicecollection-string"></a>

## AddAzureServiceBusTopic(IServiceCollection, string)

- Name: `AddAzureServiceBusTopic(IServiceCollection, string)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.c721c33efce040482b75e7ebe8b0b99a58bb717c/eventing/src/Events.Producers.AzureServiceBus/TopicServiceCollectionExtensions.cs#L26-L31)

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
