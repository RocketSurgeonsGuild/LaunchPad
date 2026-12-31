# AzureServiceBusOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus.md)
- Type: [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions.md)
- Kind: `Properties`
- Members: `15`

Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring).

<a id="administrationconnectionstring"></a>

## AdministrationConnectionString

- Name: `AdministrationConnectionString`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

The connection string [AzureServiceBusOptions.CreateTopics](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#createtopics) uses, where it is another one: the emulator manages its topics on another port.

```csharp
public string? AdministrationConnectionString { get; set; }
```

<a id="configureclient"></a>

## ConfigureClient

- Name: `ConfigureClient`
- Modifiers: `nullable` `get; set`
- Returns: `Action<ServiceBusClientOptions>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

Changes the client's other options, such as `ServiceBusClientOptions.TransportType` or a proxy. An application that sends and receives has a client for each, and this is called for both. The retry options are for receiving only: those for sending follow from [AzureServiceBusOptions.SendTimeout](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#sendtimeout).

```csharp
public Action<ServiceBusClientOptions>? ConfigureClient { get; set; }
```

<a id="connectionstring"></a>

## ConnectionString

- Name: `ConnectionString`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

A connection string of the namespace, in place of [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential). The emulator has one.

```csharp
public string? ConnectionString { get; set; }
```

<a id="countwaitingevents"></a>

## CountWaitingEvents

- Name: `CountWaitingEvents`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

Whether every event that waits to be delivered again counts towards [AzureServiceBusOptions.MaxConcurrentEvents](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxconcurrentevents), which it doesn't by default. An instance then stops taking events as soon as that many wait, and [AzureServiceBusOptions.MaxWaitingEvents](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxwaitingevents) has no effect.

```csharp
public bool CountWaitingEvents { get; set; }
```

<a id="createtopics"></a>

## CreateTopics

- Name: `CreateTopics`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

Whether the application creates the topics of its event hosts and the subscriptions they receive from when it starts, unless they exist. It is off by default, and meant for local development and tests: what it creates has the namespace's defaults, and deploying the namespace is where a production topic or subscription gets its settings.

```csharp
public bool CreateTopics { get; set; }
```

<a id="credential"></a>

## Credential

- Name: `Credential`
- Modifiers: `nullable` `get; set`
- Returns: `TokenCredential?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

Who the application is to the namespace, such as a `ManagedIdentityCredential` of Azure.Identity. It needs the role `Azure Service Bus Data Sender` to send and `Azure Service Bus Data Receiver` to receive, and `Azure Service Bus Data Owner` when [AzureServiceBusOptions.CreateTopics](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#createtopics) is on.

```csharp
public TokenCredential? Credential { get; set; }
```

<a id="fullyqualifiednamespace"></a>

## FullyQualifiedNamespace

- Name: `FullyQualifiedNamespace`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

The host name of the namespace, such as `launches.servicebus.windows.net`.

```csharp
public string? FullyQualifiedNamespace { get; set; }
```

<a id="maxconcurrentevents"></a>

## MaxConcurrentEvents

- Name: `MaxConcurrentEvents`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

How many events of one subscription this instance handles at a time, ten by default. Those that wait to be delivered again have a limit of their own, [AzureServiceBusOptions.MaxWaitingEvents](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxwaitingevents).

```csharp
public int MaxConcurrentEvents { get; set; }
```

<a id="maxhandlingtime"></a>

## MaxHandlingTime

- Name: `MaxHandlingTime`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

How long a handler may take, five minutes by default. The event stays locked to this instance for as long. After that the handler's cancellation token is cancelled, and the event is delivered again.

```csharp
public TimeSpan MaxHandlingTime { get; set; }
```

<a id="maxretrydelay"></a>

## MaxRetryDelay

- Name: `MaxRetryDelay`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

The longest an event waits before it is delivered again, five minutes by default, whoever decides the delay. The event stays locked to this instance until then, as Azure Service Bus itself has no delay between deliveries.

```csharp
public TimeSpan MaxRetryDelay { get; set; }
```

<a id="maxwaitingevents"></a>

## MaxWaitingEvents

- Name: `MaxWaitingEvents`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

How many events of one subscription can wait on this instance to be delivered again, while it goes on with others, 100 by default. Each stays locked to the instance and in its memory. One more counts towards [AzureServiceBusOptions.MaxConcurrentEvents](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxconcurrentevents) while it waits, so an instance whose handlers all fail stops taking events once it has this many and those.

```csharp
public int MaxWaitingEvents { get; set; }
```

<a id="receive"></a>

## Receive

- Name: `Receive`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

Whether the application receives the events its event hosts list with `[Receives<TEvent>]`, as it does by default. Turn it off for an instance that should leave them to the others.

```csharp
public bool Receive { get; set; }
```

<a id="retrydelay"></a>

## RetryDelay

- Name: `RetryDelay`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

How long an event that could not be handled waits before it is delivered the second time, two seconds by default. The wait doubles with each delivery, up to [AzureServiceBusOptions.MaxRetryDelay](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#maxretrydelay). A handler that answers a `Retry` with a delay decides it itself.

```csharp
public TimeSpan RetryDelay { get; set; }
```

## Remarks

With the defaults, the ten deliveries a subscription allows by default take more than thirteen minutes, so an outage that is shorter costs no event.

<a id="sendtimeout"></a>

## SendTimeout

- Name: `SendTimeout`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

How long one send may take, ten seconds by default. The outbox is leased to one instance while it sends, so this can't be long: a send that failed is tried again by the outbox and not by the client.

```csharp
public TimeSpan SendTimeout { get; set; }
```

<a id="source"></a>

## Source

- Name: `Source`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs)

The CloudEvents `source` of every event, a URI reference that says which application it is from. It is `/{ApplicationName}` by default, from the host's environment.

```csharp
public string? Source { get; set; }
```
