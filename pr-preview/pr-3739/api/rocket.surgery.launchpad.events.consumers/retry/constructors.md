# Retry Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Retry](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.consumers/retry.md)
- Kind: `Constructors`
- Members: `1`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

<a id="constructor"></a>
<a id="constructor-timespan"></a>

## Retry(TimeSpan?)

- Name: `Constructor(TimeSpan?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/eventing/src/Events.Consumers/Outcome.cs#L23)

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

```csharp
public record Retry
{
    public Retry(
        TimeSpan? Delay = null)
    {
        // ...
    }
}
```

## Parameters

- `Delay` (`TimeSpan?`) `optional`
  How long to wait before that. Without one the wait grows with each delivery. A transport has a longest delay, and waits no longer than that.
