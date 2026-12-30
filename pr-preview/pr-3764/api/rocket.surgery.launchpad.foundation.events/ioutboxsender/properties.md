# IOutboxSender Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IOutboxSender](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/ioutboxsender.md)
- Kind: `Properties`
- Members: `1`

Sends the committed events of one outbox to their brokers, wherever the outbox is kept. An application has one for each of its outboxes: ask for an `Generic.IEnumerable`1` of it.

<a id="outbox"></a>

## Outbox

- Name: `Outbox`
- Modifiers: `abstract` `get`
- Returns: `string`

The outbox's name, for logs: with Entity Framework Core, the type of the DbContext.

```csharp
public abstract string Outbox { get; }
```
