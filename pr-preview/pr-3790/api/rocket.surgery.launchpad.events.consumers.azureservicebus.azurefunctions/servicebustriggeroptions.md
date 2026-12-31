# ServiceBusTriggerOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions.md)
- Version: `2.0.1-pr.1792`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.c721c33efce040482b75e7ebe8b0b99a58bb717c/eventing/src/Events.Consumers.AzureServiceBus.AzureFunctions/ServiceBusTriggerOptions.cs)

How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

public sealed class ServiceBusTriggerOptions
{
    // ...
}
```

## Constructors

- [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggeroptions/constructors.md#constructor)

## Properties

- [Connection](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggeroptions/properties.md#connection) : `string` `get; set` -- The name of the application setting with the connection, `ServiceBus` by default. The setting holds a connection string, or settings that start with the name say which identity to use, such as `ServiceBus__fullyQualifiedNamespace`.
