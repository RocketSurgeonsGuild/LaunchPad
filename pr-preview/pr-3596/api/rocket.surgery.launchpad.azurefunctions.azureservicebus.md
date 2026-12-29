# Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus`
- Version: `2.0.1-pr.1485`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3596-merge.Sha.ecb8e255b21aab64b9fd664532a035ac24ffdf9b/src/AzureFunctions.AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus

- [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.azurefunctions.azureservicebus/servicebustriggeroptions.md) -- `class` `sealed` -- How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

### Rocket.Surgery.LaunchPad.AzureFunctions.Joints

- [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.azurefunctions.azureservicebus/servicebustriggersjoint.md) -- `class` -- Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`
