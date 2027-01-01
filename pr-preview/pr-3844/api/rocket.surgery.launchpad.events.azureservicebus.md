# Rocket.Surgery.LaunchPad.Events.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.Events.AzureServiceBus`
- Version: `2.0.1-pr.1589`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.AzureServiceBus

- [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring). The topics and subscriptions are not the application's to create: whatever deploys the namespace does.
