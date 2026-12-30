# EventSubscription

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-beta.685`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/AzureServiceBus/EventSubscription.cs)

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public sealed class EventSubscription
{
    // ...
}
```

## Constructors

- [EventSubscription(string, string, Func<IServiceProvider, IEventReceiver>)](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription/constructors.md#constructor-string-string-func-iserviceprovider-ieventreceiver) -- A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

## Properties

- [Name](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription/properties.md#name) : `string` `get` -- The subscription's name.
- [Receiver](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription/properties.md#receiver) : `Func<IServiceProvider, IEventReceiver>` `get` -- Makes what handles the event. It is called once, when the application starts.
- [Topic](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription/properties.md#topic) : `string` `get` -- The topic's name, which is the event's.
