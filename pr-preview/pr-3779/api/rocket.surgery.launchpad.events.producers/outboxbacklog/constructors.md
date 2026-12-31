# OutboxBacklog Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxBacklog](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- Kind: `Constructors`
- Members: `1`

What is in an outbox at one moment.

<a id="constructor"></a>
<a id="constructor-int-datetime-int"></a>

## OutboxBacklog(int, DateTime?, int)

- Name: `Constructor(int, DateTime?, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/eventing/src/Events.Producers/OutboxBacklog.cs#L10)

What is in an outbox at one moment.

```csharp
public record OutboxBacklog
{
    public OutboxBacklog(
        int Waiting,
        DateTime? Oldest,
        int Refused)
    {
        // ...
    }
}
```

## Parameters

- `Waiting` (`int`)
  How many messages wait to be sent.
- `Oldest` (`DateTime?`)
  When the event was published that is first in line, in UTC, or null when none waits.
- `Refused` (`int`)
  How many messages the broker refused. They are not among those that wait.
