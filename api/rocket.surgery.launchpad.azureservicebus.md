# Rocket.Surgery.LaunchPad.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Version: `2.0.1-beta.639`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.a5ef1c26dc5f2ff002afdd1b1e01d4f84f049c17/src/AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureServiceBus

- [AzureServiceBusEventSender](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md) -- `class` `sealed` -- Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.
- [AzureServiceBusOptions](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring).
- [AzureServiceBusServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions.md) -- `class` `static` -- Registers what the event hosts over Azure Service Bus send and receive with.
