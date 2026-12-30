# IEventSender

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1519`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/IEventSender.cs)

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

- [MaxSendDuration](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/ieventsender/properties.md#maxsendduration) : `TimeSpan` `abstract` `get` -- The longest one call of [IEventSender.SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

## Methods

- [SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) : `ValueTask<int>` `abstract` -- Sends as many of the events as one request to the broker can hold, from the first one on.
