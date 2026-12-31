# Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus

- Package: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`
- Version: `2.0.1-pr.1576`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/eventing/src/Events.Consumers.AzureServiceBus)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus

- [EventDelivery](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery.md) -- `class` `abstract` -- One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.
- [EventDeliveryHandler](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdeliveryhandler.md) -- `class` `sealed` -- Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.
- [EventSubscription](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription.md) -- `class` `sealed` -- A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.
- [IEventSubscriptionTriggers](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/ieventsubscriptiontriggers.md) -- `interface` -- What receives the events of every [EventSubscription](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.
- [SubscriptionServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/subscriptionservicecollectionextensions.md) -- `class` `static` -- Registers what the event hosts over Azure Service Bus receive with.
