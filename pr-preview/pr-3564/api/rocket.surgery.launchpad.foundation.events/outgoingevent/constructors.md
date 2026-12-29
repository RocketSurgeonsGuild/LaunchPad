# OutgoingEvent Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutgoingEvent](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md)
- Kind: `Constructors`
- Members: `1`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

<a id="constructor"></a>

## OutgoingEvent

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3564-merge.Sha.e623aa1b9eca9d1aeb574109806e966cd5bafd85/src/Foundation.Events/OutgoingEvent.cs#L7)

```csharp
public record OutgoingEvent
{
    public OutgoingEvent()
    {
        // ...
    }
}
```
