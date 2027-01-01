# IEventOutbox

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.753`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.1371d30c789ba47a278aa2fad084430eb26d5cca/eventing/src/Events.Producers/IEventOutbox.cs)

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.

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

- [AddAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventoutbox/methods.md#addasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Adds an event to the changes the application is about to save.
- [CanSend](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventoutbox/methods.md#cansend) : `bool` `abstract` -- Whether the outbox keeps an event: its event host lists it. The publisher asks for each event, and only adds one that is kept.
