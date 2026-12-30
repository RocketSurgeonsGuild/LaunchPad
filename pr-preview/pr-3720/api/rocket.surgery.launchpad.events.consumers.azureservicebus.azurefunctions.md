# Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`
- Version: `2.0.1-pr.1726`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events.Consumers.AzureServiceBus.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions

- [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggeroptions.md) -- `class` `sealed` -- How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions.Joints

- [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggersjoint.md) -- `class` `sealed` -- Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`
