# OutboxTimer Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md)
- Kind: `Methods`
- Members: `1`

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="runasync"></a>
<a id="runasync-timerinfo-cancellationtoken"></a>

## RunAsync(TimerInfo, CancellationToken)

- Name: `RunAsync(TimerInfo, CancellationToken)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Producers.AzureFunctions/OutboxTimer.cs#L39-L42)

Sends what waits, and counts what is left.

```csharp
public sealed class OutboxTimer
{
    public Task RunAsync(
        TimerInfo timer,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `timer` (`TimerInfo`)
  The timer.
- `cancellationToken` (`CancellationToken`)
  Cancelled when the application stops.

## Returns

`Task` -- A task that completes when nothing is left that can be sent now, or when the application stops.
