# IEventOutbox<TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventOutbox<TEvent>](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events/ieventoutbox-1.md)
- Kind: `Methods`
- Members: `1`

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md) instead.

<a id="addasync"></a>
<a id="addasync-publishedevent-tevent-eventcommit-cancellationtoken"></a>

## AddAsync(PublishedEvent<TEvent>, EventCommit?, CancellationToken)

- Name: `AddAsync(PublishedEvent<TEvent>, EventCommit?, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Adds an event to the changes the application is about to save.

```csharp
public interface IEventOutbox<TEvent>
{
    public abstract ValueTask AddAsync(
        PublishedEvent<TEvent> published,
        EventCommit? commit,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
  The event, with the ID, time and trace of its publish.
- `commit` ([EventCommit?](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.events/eventcommit.md))
  What to call once the changes are committed, and never when they aren't: it pushes the event to connected clients. Null when no host pushes the event, and there is nothing to call.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`ValueTask` -- A task that completes when the event will be saved with the application's changes.
