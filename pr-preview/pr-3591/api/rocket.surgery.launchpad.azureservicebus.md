# Rocket.Surgery.LaunchPad.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Version: `2.0.1-pr.1470`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3591-merge.Sha.9795b1e98bcee30d95f69ef2dc1c66aa4b7b8ef3/src/AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureServiceBus

- [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3591/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md) -- `class` `sealed` -- Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.
- [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3591/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3591/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3591/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3591/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring).
- [AzureServiceBusServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3591/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions.md) -- `class` `static` -- Registers what the event hosts over Azure Service Bus send and receive with.
