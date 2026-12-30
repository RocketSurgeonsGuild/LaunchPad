# Received<TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Type: [Received<TEvent>](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md)
- Kind: `Properties`
- Members: `6`

The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an `Events.Outcome`.

<a id="deliverycount"></a>

## DeliveryCount

- Name: `DeliveryCount`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/Foundation.Events.Receiving/Received.cs)

How often the event was delivered, this delivery included: 1 for the first.

```csharp
public int DeliveryCount { get; init; }
```

<a id="event"></a>

## Event

- Name: `Event`
- Modifiers: `get; init`
- Returns: `TEvent`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/Foundation.Events.Receiving/Received.cs)

The event.

```csharp
public TEvent Event { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/Foundation.Events.Receiving/Received.cs)

The ID of the publish, the same for every delivery of the event. It is unique for one [IReceivedEvent.Source](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#source).

```csharp
public string Id { get; init; }
```

<a id="source"></a>

## Source

- Name: `Source`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/Foundation.Events.Receiving/Received.cs)

Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.

```csharp
public string? Source { get; init; }
```

<a id="subscription"></a>

## Subscription

- Name: `Subscription`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/Foundation.Events.Receiving/Received.cs)

The subscription the event was received from, as the event host that receives it names it, or null when no event host did.

```csharp
public string? Subscription { get; init; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `nullable` `get; init`
- Returns: `DateTimeOffset?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/Foundation.Events.Receiving/Received.cs)

When the event was published, or null when the message doesn't say it.

```csharp
public DateTimeOffset? Time { get; init; }
```
