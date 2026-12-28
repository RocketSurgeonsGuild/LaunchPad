# AzureServiceBusOptions Properties

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions.md)
- Kind: `Properties`
- Members: `8`

Where the event hosts over Azure Service Bus send their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#connectionstring).

<a id="administrationconnectionstring"></a>

## AdministrationConnectionString

- Name: `AdministrationConnectionString`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

The connection string [AzureServiceBusOptions.CreateTopics](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#createtopics) uses, where it is another one: the emulator manages its topics on another port.

```csharp
public string? AdministrationConnectionString { get; set; }
```

<a id="configureclient"></a>

## ConfigureClient

- Name: `ConfigureClient`
- Modifiers: `nullable` `get; set`
- Returns: `Action<ServiceBusClientOptions>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

Changes the client's other options, such as `ServiceBusClientOptions.TransportType` or a proxy. Its retry options are LaunchPad's: they follow from [AzureServiceBusOptions.SendTimeout](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#sendtimeout).

```csharp
public Action<ServiceBusClientOptions>? ConfigureClient { get; set; }
```

<a id="connectionstring"></a>

## ConnectionString

- Name: `ConnectionString`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

A connection string of the namespace, in place of [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#credential). The emulator has one.

```csharp
public string? ConnectionString { get; set; }
```

<a id="createtopics"></a>

## CreateTopics

- Name: `CreateTopics`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

Whether the application creates the topics its event hosts send to when it starts, unless they exist. It is off by default, and meant for local development and tests: a topic it creates has the namespace's defaults, and deploying the namespace is where a production topic gets its settings.

```csharp
public bool CreateTopics { get; set; }
```

<a id="credential"></a>

## Credential

- Name: `Credential`
- Modifiers: `nullable` `get; set`
- Returns: `TokenCredential?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

Who the application is to the namespace, such as a `ManagedIdentityCredential` of Azure.Identity. It needs the role `Azure Service Bus Data Sender`, and `Azure Service Bus Data Owner` when [AzureServiceBusOptions.CreateTopics](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azureservicebus/azureservicebusoptions/properties.md#createtopics) is on.

```csharp
public TokenCredential? Credential { get; set; }
```

<a id="fullyqualifiednamespace"></a>

## FullyQualifiedNamespace

- Name: `FullyQualifiedNamespace`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

The host name of the namespace, such as `launches.servicebus.windows.net`.

```csharp
public string? FullyQualifiedNamespace { get; set; }
```

<a id="sendtimeout"></a>

## SendTimeout

- Name: `SendTimeout`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

How long one send may take, ten seconds by default. The outbox is leased to one instance while it sends, so this can't be long: a send that failed is tried again by the outbox and not by the client.

```csharp
public TimeSpan SendTimeout { get; set; }
```

<a id="source"></a>

## Source

- Name: `Source`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureServiceBus/AzureServiceBusOptions.cs)

The CloudEvents `source` of every event, a URI reference that says which application it is from. It is `/{ApplicationName}` by default, from the host's environment.

```csharp
public string? Source { get; set; }
```
