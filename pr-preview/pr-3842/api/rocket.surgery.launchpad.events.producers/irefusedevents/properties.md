# IRefusedEvents Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IRefusedEvents](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers/irefusedevents.md)
- Kind: `Properties`
- Members: `1`

The events of one outbox that the broker refused, such as one that is too large for its topic. They stay in the outbox for [OutboxOptions.RefusedRetention](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#refusedretention), and are sent again only when the application asks for it here. An application has one for each of its outboxes: ask for an `Generic.IEnumerable`1` of it when there are several.

<a id="outbox"></a>

## Outbox

- Name: `Outbox`
- Modifiers: `abstract` `get`
- Returns: `string`

The outbox's name: with Entity Framework Core, the type of the DbContext.

```csharp
public abstract string Outbox { get; }
```
