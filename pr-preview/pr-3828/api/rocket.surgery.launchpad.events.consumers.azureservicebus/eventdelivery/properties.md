# EventDelivery Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [EventDelivery](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery.md)
- Kind: `Properties`
- Members: `6`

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

<a id="eventid"></a>

## EventId

- Name: `EventId`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/eventing/src/Events.Consumers.AzureServiceBus/EventDelivery.cs#L23)

The ID of the event in it, which can be another one than the message's.

```csharp
public string EventId { get; }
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/eventing/src/Events.Consumers.AzureServiceBus/EventDelivery.cs#L28)

How long the delivery may take in all, the wait before the next one included, or `null` for no limit but the options'.

```csharp
public virtual TimeSpan? MaxDuration { get; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get`
- Returns: `ServiceBusReceivedMessage`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/eventing/src/Events.Consumers.AzureServiceBus/EventDelivery.cs#L18)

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
