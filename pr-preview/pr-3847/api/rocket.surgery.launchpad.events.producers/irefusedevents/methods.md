# IRefusedEvents Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IRefusedEvents](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/irefusedevents.md)
- Kind: `Methods`
- Members: `3`

The events of one outbox that the broker refused, such as one that is too large for its topic. They stay in the outbox for [OutboxOptions.RefusedRetention](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#refusedretention), and are sent again only when the application asks for it here. An application has one for each of its outboxes. When there are several, ask for one by its key, the outbox's name: with Entity Framework Core that of the DbContext's type, without its namespace.

<a id="listasync"></a>
<a id="listasync-int-outboxmessage-cancellationtoken"></a>

## ListAsync(int, OutboxMessage?, CancellationToken)

- Name: `ListAsync(int, OutboxMessage?, CancellationToken)`
- Modifiers: `abstract`
- Returns: [Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxmessage.md)

Lists the refused events, the ones first that were refused first. [OutboxMessage.RefusedReason](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason) says why, and [OutboxMessage.RefusedAt](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat) when.

```csharp
public interface IRefusedEvents
{
    public abstract Task<IReadOnlyList<OutboxMessage>> ListAsync(
        int count = 100,
        OutboxMessage? after = null,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `count` (`int`) `optional`
  The most events to return. Fewer than that means there are no others.
- `after` ([OutboxMessage?](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxmessage.md)) `optional`
  The last event of the call before, to go on behind it, or null to begin.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

[Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) -- The events. One that two event hosts list is there once for each host that refused it.

<a id="resendallasync"></a>
<a id="resendallasync-cancellationtoken"></a>

## ResendAllAsync(CancellationToken)

- Name: `ResendAllAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<int>`

Has every refused event sent again, each with the ID it was published with.

```csharp
public interface IRefusedEvents
{
    public abstract Task<int> ResendAllAsync(
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`Task<int>` -- How many there were, one for each event and event host.

<a id="resendasync"></a>
<a id="resendasync-string-cancellationtoken"></a>

## ResendAsync(string, CancellationToken)

- Name: `ResendAsync(string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<bool>`

Has one refused event sent again, with the ID it was published with, on every event host whose broker refused it.

```csharp
public interface IRefusedEvents
{
    public abstract Task<bool> ResendAsync(
        string eventId,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `eventId` (`string`)
  The event's ID, [OutboxMessage.EventId](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#eventid).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`Task<bool>` -- Whether there was such a refused event.

## Remarks

It doesn't wait until the event is sent: whatever sends the outbox does that next. An event that is refused again is back in the list.
