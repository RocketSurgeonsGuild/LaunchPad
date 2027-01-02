# OutboxBacklog Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxBacklog](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- Kind: `Constructors`
- Members: `1`

What is in an outbox at one moment.

<a id="constructor"></a>
<a id="constructor-int-datetimeoffset-int"></a>

## OutboxBacklog(int, DateTimeOffset?, int)

- Name: `Constructor(int, DateTimeOffset?, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Producers/OutboxBacklog.cs#L10)

What is in an outbox at one moment.

```csharp
public record OutboxBacklog
{
    public OutboxBacklog(
        int Waiting,
        DateTimeOffset? Oldest,
        int Refused)
    {
        // ...
    }
}
```

## Parameters

- `Waiting` (`int`)
  How many messages wait to be sent.
- `Oldest` (`DateTimeOffset?`)
  When the event was published that is first in line, in UTC, or null when none waits.
- `Refused` (`int`)
  How many messages the broker refused. They are not among those that wait.
