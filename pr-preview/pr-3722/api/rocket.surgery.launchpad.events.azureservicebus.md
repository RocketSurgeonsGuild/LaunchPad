# Rocket.Surgery.LaunchPad.Events.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.Events.AzureServiceBus`
- Version: `2.0.1-pr.1736`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.AzureServiceBus

- [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebuseventsender.md) -- `class` `sealed` -- Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.
- [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring).
- [AzureServiceBusServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusservicecollectionextensions.md) -- `class` `static` -- Registers what the event hosts over Azure Service Bus send and receive with.
- [EventDelivery](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/eventdelivery.md) -- `class` `abstract` -- One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.
- [EventDeliveryHandler](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/eventdeliveryhandler.md) -- `class` `sealed` -- Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.
- [EventSubscription](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/eventsubscription.md) -- `class` `sealed` -- A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.
- [IEventSubscriptionTriggers](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/ieventsubscriptiontriggers.md) -- `interface` -- What receives the events of every [EventSubscription](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.
