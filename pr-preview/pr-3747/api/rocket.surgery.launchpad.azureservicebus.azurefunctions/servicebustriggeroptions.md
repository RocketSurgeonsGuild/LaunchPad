# ServiceBusTriggerOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.azureservicebus.azurefunctions.md)
- Version: `2.0.1-pr.1697`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3747-merge.Sha.4f280792f64bbc6e9004be5d37f1a901533d8404/eventing/src/AzureServiceBus.AzureFunctions/ServiceBusTriggerOptions.cs)

How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions;

public sealed class ServiceBusTriggerOptions
{
    // ...
}
```

## Constructors

- [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggeroptions/constructors.md#constructor)

## Properties

- [Connection](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggeroptions/properties.md#connection) : `string` `get; set` -- The name of the application setting with the connection, `ServiceBus` by default. The setting holds a connection string, or settings that start with the name say which identity to use, such as `ServiceBus__fullyQualifiedNamespace`.
