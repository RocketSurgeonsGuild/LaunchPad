# TopicServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/eventing/src/Events.Producers.AzureServiceBus/TopicServiceCollectionExtensions.cs)

Registers what the event hosts over Azure Service Bus send with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

public static class TopicServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers.azureservicebus/topicservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) : `IServiceCollection` `extension` -- Registers a topic an event host sends to, and the application's connection to the namespace. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host lists. Adding a topic again changes nothing.
