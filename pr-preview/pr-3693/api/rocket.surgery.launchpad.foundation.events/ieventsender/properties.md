# IEventSender Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3693/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventSender](/LaunchPad/pr-preview/pr-3693/api/rocket.surgery.launchpad.foundation.events/ieventsender.md)
- Kind: `Properties`
- Members: `1`

Sends one event of one event host to a broker. A transport implements it, and an outbox calls it for the events that are committed.

<a id="maxsendduration"></a>

## MaxSendDuration

- Name: `MaxSendDuration`
- Modifiers: `abstract` `get`
- Returns: `TimeSpan`

The longest one call of [IEventSender.SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3693/api/rocket.surgery.launchpad.foundation.events/ieventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

```csharp
public abstract TimeSpan MaxSendDuration { get; }
```
