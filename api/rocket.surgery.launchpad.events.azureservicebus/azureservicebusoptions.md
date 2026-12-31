# AzureServiceBusOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus.md)
- Version: `2.0.1-beta.735`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

public sealed class AzureServiceBusOptions
{
    // ...
}
```

## Constructors

- [AzureServiceBusOptions](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/constructors.md#constructor)

## Properties

- [AdministrationConnectionString](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#administrationconnectionstring) : `string?` `get; set` -- The connection string [AzureServiceBusOptions.CreateTopics](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#createtopics) uses, where it is another one: the emulator manages its topics on another port.
- [ConfigureClient](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#configureclient) : `Action<ServiceBusClientOptions>` `get; set` -- Changes the client's other options, such as `ServiceBusClientOptions.TransportType` or a proxy. An application that sends and receives has a client for each, and this is called for both. The retry options are for receiving only: those for sending follow from [AzureServiceBusOptions.SendTimeout](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#sendtimeout).
- [ConnectionString](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring) : `string?` `get; set` -- A connection string of the namespace, in place of [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential). The emulator has one.
- [CountWaitingEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#countwaitingevents) : `bool` `get; set` -- Whether every event that waits to be delivered again counts towards [AzureServiceBusOptions.MaxConcurrentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxconcurrentevents), which it doesn't by default. An instance then stops taking events as soon as that many wait, and [AzureServiceBusOptions.MaxWaitingEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxwaitingevents) has no effect.
- [CreateTopics](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#createtopics) : `bool` `get; set` -- Whether the application creates the topics of its event hosts and the subscriptions they receive from when it starts, unless they exist. It is off by default, and meant for local development and tests: what it creates has the namespace's defaults, and deploying the namespace is where a production topic or subscription gets its settings.
- [Credential](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential) : `TokenCredential?` `get; set` -- Who the application is to the namespace, such as a `ManagedIdentityCredential` of Azure.Identity. It needs the role `Azure Service Bus Data Sender` to send and `Azure Service Bus Data Receiver` to receive, and `Azure Service Bus Data Owner` when [AzureServiceBusOptions.CreateTopics](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#createtopics) is on.
- [FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) : `string?` `get; set` -- The host name of the namespace, such as `launches.servicebus.windows.net`.
- [MaxConcurrentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxconcurrentevents) : `int` `get; set` -- How many events of one subscription this instance handles at a time, ten by default. Those that wait to be delivered again have a limit of their own, [AzureServiceBusOptions.MaxWaitingEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxwaitingevents).
- [MaxHandlingTime](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxhandlingtime) : `TimeSpan` `get; set` -- How long a handler may take, five minutes by default. The event stays locked to this instance for as long. After that the handler's cancellation token is cancelled, and the event is delivered again.
- [MaxRetryDelay](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxretrydelay) : `TimeSpan` `get; set` -- The longest an event waits before it is delivered again, five minutes by default, whoever decides the delay. The event stays locked to this instance until then, as Azure Service Bus itself has no delay between deliveries.
- [MaxWaitingEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxwaitingevents) : `int` `get; set` -- How many events of one subscription can wait on this instance to be delivered again, while it goes on with others, 100 by default. Each stays locked to the instance and in its memory. One more counts towards [AzureServiceBusOptions.MaxConcurrentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxconcurrentevents) while it waits, so an instance whose handlers all fail stops taking events once it has this many and those.
- [Receive](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#receive) : `bool` `get; set` -- Whether the application receives the events its event hosts list with `[Receives<TEvent>]`, as it does by default. Turn it off for an instance that should leave them to the others.
- [RetryDelay](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#retrydelay) : `TimeSpan` `get; set` -- How long an event that could not be handled waits before it is delivered the second time, two seconds by default. The wait doubles with each delivery, up to [AzureServiceBusOptions.MaxRetryDelay](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxretrydelay). A handler that answers a `Retry` with a delay decides it itself.
- [SendTimeout](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#sendtimeout) : `TimeSpan` `get; set` -- How long one send may take, ten seconds by default. The outbox is leased to one instance while it sends, so this can't be long: a send that failed is tried again by the outbox and not by the client.
- [Source](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#source) : `string?` `get; set` -- The CloudEvents `source` of every event, a URI reference that says which application it is from. It is `/{ApplicationName}` by default, from the host's environment.
