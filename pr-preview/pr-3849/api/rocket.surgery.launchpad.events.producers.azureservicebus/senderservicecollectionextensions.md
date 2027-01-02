# SenderServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers.AzureServiceBus/SenderServiceCollectionExtensions.cs)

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

- [AddAzureServiceBusSender(IServiceCollection)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/senderservicecollectionextensions/methods.md#addazureservicebussender-iservicecollection) : `IServiceCollection` `extension` -- Registers the application's connection to the namespace, with which it sends. The `Add{Host}` LaunchPad's analyzer writes for a host that sends calls it. Calling it again changes nothing.
