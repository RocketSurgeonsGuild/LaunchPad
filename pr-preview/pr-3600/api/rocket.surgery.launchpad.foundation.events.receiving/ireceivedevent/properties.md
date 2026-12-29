# IReceivedEvent Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Type: [IReceivedEvent](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent.md)
- Kind: `Properties`
- Members: `5`

What every `Events.Received`1` knows about its message, whatever the event. A Keryx behavior that is only for received events constrains its request to it.

<a id="deliverycount"></a>

## DeliveryCount

- Name: `DeliveryCount`
- Modifiers: `abstract` `get`
- Returns: `int`

How often the event was delivered, this delivery included: 1 for the first.

```csharp
public abstract int DeliveryCount { get; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `abstract` `get`
- Returns: `string`

The ID of the publish, the same for every delivery of the event. It is unique for one [IReceivedEvent.Source](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#source).

```csharp
public abstract string Id { get; }
```

<a id="source"></a>

## Source

- Name: `Source`
- Modifiers: `abstract` `nullable` `get`
- Returns: `string?`

Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.

```csharp
public abstract string? Source { get; }
```

<a id="subscription"></a>

## Subscription

- Name: `Subscription`
- Modifiers: `abstract` `nullable` `get`
- Returns: `string?`

The subscription the event was received from, as the event host that receives it names it, or null when no event host did.

```csharp
public abstract string? Subscription { get; }
```

<a id="time"></a>

## Time

- Name: `Time`
- Modifiers: `abstract` `nullable` `get`
- Returns: `DateTimeOffset?`

When the event was published, or null when the message doesn't say it.

```csharp
public abstract DateTimeOffset? Time { get; }
```
