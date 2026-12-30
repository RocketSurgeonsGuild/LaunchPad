# Rocket.Surgery.LaunchPad.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Version: `2.0.1-beta.684`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/eventing/src/AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureServiceBus

- [AzureServiceBusEventSender](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md) -- `class` `sealed` -- Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.
- [AzureServiceBusOptions](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions.md) -- `class` `sealed` -- Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring).
- [AzureServiceBusServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions.md) -- `class` `static` -- Registers what the event hosts over Azure Service Bus send and receive with.
- [EventDelivery](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventdelivery.md) -- `class` `abstract` -- One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.
- [EventDeliveryHandler](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventdeliveryhandler.md) -- `class` `sealed` -- Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.
- [EventSubscription](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md) -- `class` `sealed` -- A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.
- [IEventSubscriptionTriggers](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/ieventsubscriptiontriggers.md) -- `interface` -- What receives the events of every [EventSubscription](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.
