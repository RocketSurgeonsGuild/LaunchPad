# EventSubscription

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Version: `2.0.1-pr.1582`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.ced9bc58e70ba1df97876bfad26b436b73d87fdb/eventing/src/Events.Consumers.AzureServiceBus/EventSubscription.cs)

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

public sealed class EventSubscription
{
    // ...
}
```

## Constructors

- [EventSubscription(string, string, string, Func<IServiceProvider, IEventReceiver>)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription/constructors.md#constructor-string-string-string-func-iserviceprovider-ieventreceiver) -- A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

## Properties

- [EventHost](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription/properties.md#eventhost) : `string` `get` -- The full name of the event host that receives the event.
- [Name](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription/properties.md#name) : `string` `get` -- The subscription's name.
- [Receiver](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription/properties.md#receiver) : `Func<IServiceProvider, IEventReceiver>` `get` -- Makes what handles the event. It is called once, when the application starts.
- [Topic](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription/properties.md#topic) : `string` `get` -- The topic's name, which is the event's.
