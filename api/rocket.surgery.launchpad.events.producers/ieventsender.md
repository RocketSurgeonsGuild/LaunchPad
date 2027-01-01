# IEventSender

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.750`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/eventing/src/Events.Producers/IEventSender.cs)

Sends one event of one event host to a broker. A transport implements it, and an outbox calls it for the events that are committed.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventSender
{
    // ...
}
```

## Properties

- [MaxSendDuration](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventsender/properties.md#maxsendduration) : `TimeSpan` `abstract` `get` -- The longest one call of [IEventSender.SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

## Methods

- [SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) : `ValueTask<int>` `abstract` -- Sends as many of the events as one request to the broker can hold, from the first one on.
