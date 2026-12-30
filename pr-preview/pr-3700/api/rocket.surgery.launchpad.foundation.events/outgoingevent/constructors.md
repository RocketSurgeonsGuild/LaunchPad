# OutgoingEvent Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3700/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutgoingEvent](/LaunchPad/pr-preview/pr-3700/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md)
- Kind: `Constructors`
- Members: `1`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

<a id="constructor"></a>

## OutgoingEvent

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3700-merge.Sha.dfa9628820d69cd8b9b100fbf24e98386777e6d4/src/Foundation.Events/OutgoingEvent.cs#L7)

```csharp
public record OutgoingEvent
{
    public OutgoingEvent()
    {
        // ...
    }
}
```
