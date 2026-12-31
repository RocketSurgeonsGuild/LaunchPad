# OutboxTimer Methods

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md)
- Kind: `Methods`
- Members: `1`

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="runasync"></a>
<a id="runasync-timerinfo-cancellationtoken"></a>

## RunAsync(TimerInfo, CancellationToken)

- Name: `RunAsync(TimerInfo, CancellationToken)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/eventing/src/AzureFunctions.Events/OutboxTimer.cs#L39)

Sends what waits, and cleans the inboxes.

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

`Task` -- A task that completes when nothing is left that can be sent now.
