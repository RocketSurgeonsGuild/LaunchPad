# OutboxBacklog Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxBacklog](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- Kind: `Constructors`
- Members: `1`

What is in an outbox at one moment.

<a id="constructor"></a>
<a id="constructor-int-datetime-int"></a>

## OutboxBacklog(int, DateTime?, int)

- Name: `Constructor(int, DateTime?, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/eventing/src/Events.Producers/OutboxBacklog.cs#L10)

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
