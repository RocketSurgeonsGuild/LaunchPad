# OutgoingEvent Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.md)
- Type: [OutgoingEvent](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/outgoingevent.md)
- Kind: `Constructors`
- Members: `1`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

<a id="constructor"></a>

## OutgoingEvent

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events/OutgoingEvent.cs#L7)

```csharp
public record OutgoingEvent
{
    public OutgoingEvent()
    {
        // ...
    }
}
```
