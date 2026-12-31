# Retry Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Retry](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.consumers/retry.md)
- Kind: `Constructors`
- Members: `1`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

<a id="constructor"></a>
<a id="constructor-timespan"></a>

## Retry(TimeSpan?)

- Name: `Constructor(TimeSpan?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events.Consumers/Outcome.cs#L23)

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
