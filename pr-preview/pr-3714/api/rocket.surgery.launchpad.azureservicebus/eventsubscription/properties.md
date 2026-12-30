# EventSubscription Properties

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [EventSubscription](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md)
- Kind: `Properties`
- Members: `3`

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/eventing/src/AzureServiceBus/EventSubscription.cs#L25)

The subscription's name.

```csharp
public string Name { get; }
```

<a id="receiver"></a>

## Receiver

- Name: `Receiver`
- Modifiers: `get`
- Returns: `Func<IServiceProvider, IEventReceiver>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/eventing/src/AzureServiceBus/EventSubscription.cs#L30)

Makes what handles the event. It is called once, when the application starts.

```csharp
public Func<IServiceProvider, IEventReceiver> Receiver { get; }
```

<a id="topic"></a>

## Topic

- Name: `Topic`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/eventing/src/AzureServiceBus/EventSubscription.cs#L20)

The topic's name, which is the event's.

```csharp
public string Topic { get; }
```
