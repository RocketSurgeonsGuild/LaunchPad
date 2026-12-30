# Retry Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Retry](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.foundation.events/retry.md)
- Kind: `Constructors`
- Members: `1`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

<a id="constructor"></a>
<a id="constructor-timespan"></a>

## Retry(TimeSpan?)

- Name: `Constructor(TimeSpan?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3615-merge.Sha.d1d8f79b1862bf92b243ecbd7eeb8723ee36b1a4/src/Foundation.Events/Outcome.cs#L22)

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
