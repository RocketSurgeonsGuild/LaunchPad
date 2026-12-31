# EventDelivery Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [EventDelivery](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery.md)
- Kind: `Methods`
- Members: `3`

One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.

<a id="abandonasync"></a>
<a id="abandonasync-dictionary-string-object"></a>

## AbandonAsync(Dictionary<string, object>)

- Name: `AbandonAsync(Dictionary<string, object>)`
- Modifiers: `abstract`
- Returns: `Task`

Gives the message back, which the broker then delivers again.

```csharp
public abstract class EventDelivery
{
    public abstract Task AbandonAsync(
        Dictionary<string, object>? properties)
    {
        // ...
    }
}
```

## Parameters

- `properties` (`Dictionary<string, object>`)
  Properties the message gets, if any.

## Returns

`Task` -- A task that completes when the broker has confirmed it.

<a id="completeasync"></a>

## CompleteAsync

- Name: `CompleteAsync`
- Modifiers: `abstract`
- Returns: `Task`

Takes the message off the subscription.

```csharp
public abstract class EventDelivery
{
    public abstract Task CompleteAsync()
    {
        // ...
    }
}
```

## Returns

`Task` -- A task that completes when the broker has confirmed it.

<a id="deadletterasync"></a>
<a id="deadletterasync-string-string"></a>

## DeadLetterAsync(string, string?)

- Name: `DeadLetterAsync(string, string?)`
- Modifiers: `abstract`
- Returns: `Task`

Moves the message to the dead-letter queue.

```csharp
public abstract class EventDelivery
{
    public abstract Task DeadLetterAsync(
        string reason,
        string? description)
    {
        // ...
    }
}
```

## Parameters

- `reason` (`string`)
  Why.
- `description` (`string?`)
  Why, in more words.

## Returns

`Task` -- A task that completes when the broker has confirmed it.
