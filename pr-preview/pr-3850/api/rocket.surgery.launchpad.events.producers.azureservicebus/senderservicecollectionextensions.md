# SenderServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers.AzureServiceBus/SenderServiceCollectionExtensions.cs)

Registers what the event hosts over Azure Service Bus send with.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

public static class SenderServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddAzureServiceBusSender(IServiceCollection)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azureservicebus/senderservicecollectionextensions/methods.md#addazureservicebussender-iservicecollection) : `IServiceCollection` `extension` -- Registers the application's connection to the namespace, with which it sends. The `Add{Host}` LaunchPad's analyzer writes for a host that sends calls it. Calling it again changes nothing.
