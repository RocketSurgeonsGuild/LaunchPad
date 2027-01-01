# IEventOutbox

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/IEventOutbox.cs)

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventOutbox
{
    // ...
}
```

## Remarks

It is called before anything is committed. An event whose changes are rolled back, or never saved, is never sent.

## Methods

- [AddAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventoutbox/methods.md#addasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Adds an event to the changes the application is about to save.
- [CanSend](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventoutbox/methods.md#cansend) : `bool` `abstract` -- Whether the outbox keeps an event: its event host lists it. The publisher asks for each event, and only adds one that is kept.
