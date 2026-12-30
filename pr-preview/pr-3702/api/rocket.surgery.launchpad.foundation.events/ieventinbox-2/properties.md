# IEventInbox<TRequest, TResponse> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3702/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventInbox<TRequest, TResponse>](/LaunchPad/pr-preview/pr-3702/api/rocket.surgery.launchpad.foundation.events/ieventinbox-2.md)
- Kind: `Properties`
- Members: `1`

Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx host asks for it once the event is valid.

<a id="subscription"></a>

## Subscription

- Name: `Subscription`
- Modifiers: `abstract` `get`
- Returns: `string`

The subscription whose events this is for.

```csharp
public abstract string IEventInbox<TRequest, Subscription { get; }
```
