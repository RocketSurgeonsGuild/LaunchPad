# IEventOutbox Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IEventOutbox](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventoutbox.md)
- Kind: `Methods`
- Members: `2`

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.

<a id="addasync"></a>
<a id="addasync-publishedevent-tevent-cancellationtoken"></a>

## AddAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `AddAsync(PublishedEvent<TEvent>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Adds an event to the changes the application is about to save.

```csharp
public interface IEventOutbox
{
    public abstract ValueTask AddAsync<TEvent>(
        PublishedEvent<TEvent> published,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md))
  The event, with the ID, time and trace of its publish.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`ValueTask` -- A task that completes when the event will be saved with the application's changes.

<a id="cansend"></a>

## CanSend

- Name: `CanSend`
- Modifiers: `abstract`
- Returns: `bool`

Whether the outbox keeps an event: its event host lists it. The publisher asks for each event, and only adds one that is kept.

```csharp
public interface IEventOutbox
{
    public abstract bool CanSend<TEvent>()
    {
        // ...
    }
}
```

## Returns

`bool` -- Whether [IEventOutbox.AddAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventoutbox/methods.md#addasync-publishedevent-tevent-cancellationtoken) takes the event.
