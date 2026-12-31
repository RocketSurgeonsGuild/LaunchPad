# Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions`
- Version: `2.0.1-pr.1758`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/eventing/src/AzureServiceBus.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions

- [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggeroptions.md) -- `class` `sealed` -- How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

### Rocket.Surgery.LaunchPad.AzureServiceBus.Joints

- [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggersjoint.md) -- `class` `sealed` -- Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`
