# EventDelivery Properties

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [EventDelivery](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.azureservicebus/eventdelivery.md)
- Kind: `Properties`
- Members: `5`

One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.

<a id="abort"></a>

## Abort

- Name: `Abort`
- Modifiers: `abstract` `get`
- Returns: `CancellationToken`

Cancelled when the handlers have to stop, as the application does.

```csharp
public abstract CancellationToken Abort { get; }
```

<a id="lost"></a>

## Lost

- Name: `Lost`
- Modifiers: `abstract` `get`
- Returns: `CancellationToken`

Cancelled when the message isn't locked to this instance any more, so its handler stops and there is nothing to settle.

```csharp
public abstract CancellationToken Lost { get; }
```

<a id="maxduration"></a>

## MaxDuration

- Name: `MaxDuration`
- Modifiers: `virtual` `nullable` `get`
- Returns: `TimeSpan?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/eventing/src/AzureServiceBus/EventDelivery.cs#L23)

How long the delivery may take in all, the wait before the next one included, or `null` for no limit but the options'.

```csharp
public virtual TimeSpan? MaxDuration { get; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get`
- Returns: `ServiceBusReceivedMessage`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/eventing/src/AzureServiceBus/EventDelivery.cs#L18)

The message.

```csharp
public ServiceBusReceivedMessage Message { get; }
```

<a id="stopping"></a>

## Stopping

- Name: `Stopping`
- Modifiers: `abstract` `get`
- Returns: `CancellationToken`

Cancelled when nothing should wait for its next delivery any longer.

```csharp
public abstract CancellationToken Stopping { get; }
```
