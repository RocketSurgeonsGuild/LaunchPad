# EventSubscription Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [EventSubscription](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription.md)
- Kind: `Properties`
- Members: `4`

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/eventing/src/Events.Consumers.AzureServiceBus/EventSubscription.cs#L29)

The full name of the event host that receives the event.

```csharp
public string EventHost { get; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/eventing/src/Events.Consumers.AzureServiceBus/EventSubscription.cs#L24)

The subscription's name.

```csharp
public string Name { get; }
```

<a id="receiver"></a>

## Receiver

- Name: `Receiver`
- Modifiers: `get`
- Returns: `Func<IServiceProvider, IEventReceiver>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/eventing/src/Events.Consumers.AzureServiceBus/EventSubscription.cs#L34)

Makes what handles the event. It is called once, when the application starts.

```csharp
public Func<IServiceProvider, IEventReceiver> Receiver { get; }
```

<a id="topic"></a>

## Topic

- Name: `Topic`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/eventing/src/Events.Consumers.AzureServiceBus/EventSubscription.cs#L19)

The topic's name, which is the event's.

```csharp
public string Topic { get; }
```
