# OutgoingEvent Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutgoingEvent](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/outgoingevent.md)
- Kind: `Constructors`
- Members: `1`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

<a id="constructor"></a>

## OutgoingEvent

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Producers/OutgoingEvent.cs#L7)

```csharp
public record OutgoingEvent
{
    public OutgoingEvent()
    {
        // ...
    }
}
```
