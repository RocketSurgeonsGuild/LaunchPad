# AzureServiceBusOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1453`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3562-merge.Sha.71a03d28916172028d428bb2a1a46f3cd368672d/src/AzureServiceBus/AzureServiceBusOptions.cs)

Where the event hosts over Azure Service Bus send their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public sealed class AzureServiceBusOptions
{
    // ...
}
```

## Constructors

- [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/constructors.md#constructor)

## Properties

- [AdministrationConnectionString](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#administrationconnectionstring) : `string?` `get; set` -- The connection string [AzureServiceBusOptions.CreateTopics](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#createtopics) uses, where it is another one: the emulator manages its topics on another port.
- [ConfigureClient](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#configureclient) : `Action<ServiceBusClientOptions>` `get; set` -- Changes the client's other options, such as `ServiceBusClientOptions.TransportType` or a proxy. Its retry options are LaunchPad's: they follow from [AzureServiceBusOptions.SendTimeout](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#sendtimeout).
- [ConnectionString](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring) : `string?` `get; set` -- A connection string of the namespace, in place of [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential). The emulator has one.
- [CreateTopics](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#createtopics) : `bool` `get; set` -- Whether the application creates the topics its event hosts send to when it starts, unless they exist. It is off by default, and meant for local development and tests: a topic it creates has the namespace's defaults, and deploying the namespace is where a production topic gets its settings.
- [Credential](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential) : `TokenCredential?` `get; set` -- Who the application is to the namespace, such as a `ManagedIdentityCredential` of Azure.Identity. It needs the role `Azure Service Bus Data Sender`, and `Azure Service Bus Data Owner` when [AzureServiceBusOptions.CreateTopics](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#createtopics) is on.
- [FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) : `string?` `get; set` -- The host name of the namespace, such as `launches.servicebus.windows.net`.
- [SendTimeout](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#sendtimeout) : `TimeSpan` `get; set` -- How long one send may take, ten seconds by default. The outbox is leased to one instance while it sends, so this can't be long: a send that failed is tried again by the outbox and not by the client.
- [Source](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#source) : `string?` `get; set` -- The CloudEvents `source` of every event, a URI reference that says which application it is from. It is `/{ApplicationName}` by default, from the host's environment.
