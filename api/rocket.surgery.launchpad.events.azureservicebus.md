# Rocket.Surgery.LaunchPad.Events.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.Events.AzureServiceBus`
- Version: `2.0.1-beta.751`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.AzureServiceBus

- [AzureServiceBusOptions](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring). The topics and subscriptions are not the application's to create: whatever deploys the namespace does.
