# Rocket.Surgery.LaunchPad.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Version: `2.0.1-pr.1462`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3571-merge.Sha.6a4353e04eab6c3d4821c55ee588d8a04d8069aa/src/AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureServiceBus

- [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md) -- `class` `sealed` -- Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.
- [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring).
- [AzureServiceBusServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions.md) -- `class` `static` -- Registers what the event hosts over Azure Service Bus send with.
