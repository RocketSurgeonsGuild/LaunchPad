# IEventSender

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.684`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/eventing/src/Foundation.Events/IEventSender.cs)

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

- [MaxSendDuration](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventsender/properties.md#maxsendduration) : `TimeSpan` `abstract` `get` -- The longest one call of [IEventSender.SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

## Methods

- [SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) : `ValueTask<int>` `abstract` -- Sends as many of the events as one request to the broker can hold, from the first one on.
