# IEventOutbox<TEvent>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1474`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.37ea04c26bb2325cabfb67a55260920f744eec9f/src/Foundation.Events/IEventOutbox.cs)

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md) instead.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventOutbox<TEvent>
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TEvent` -- The event's type.

## Remarks

It is called before anything is committed. An event whose changes are rolled back, or never saved, is never sent.

## Methods

- [AddAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events/ieventoutbox-1/methods.md#addasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Adds an event to the changes the application is about to save.
