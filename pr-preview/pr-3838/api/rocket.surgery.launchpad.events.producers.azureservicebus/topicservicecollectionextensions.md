# TopicServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/eventing/src/Events.Producers.AzureServiceBus/TopicServiceCollectionExtensions.cs)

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

- [AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.producers.azureservicebus/topicservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) : `IServiceCollection` `extension` -- Registers a topic an event host sends to, and the application's connection to the namespace. The `Add{Host}` LaunchPad's analyzer writes for the host calls it for each event the host lists. Adding a topic again changes nothing.
