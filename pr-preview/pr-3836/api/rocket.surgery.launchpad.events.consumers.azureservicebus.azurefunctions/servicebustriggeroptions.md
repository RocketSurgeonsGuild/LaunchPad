# ServiceBusTriggerOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/eventing/src/Events.Consumers.AzureServiceBus.AzureFunctions/ServiceBusTriggerOptions.cs)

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

- [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggeroptions/constructors.md#constructor)

## Properties

- [Connection](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggeroptions/properties.md#connection) : `string` `get; set` -- The name of the application setting with the connection, `ServiceBus` by default. The setting holds a connection string, or settings that start with the name say which identity to use, such as `ServiceBus__fullyQualifiedNamespace`.
