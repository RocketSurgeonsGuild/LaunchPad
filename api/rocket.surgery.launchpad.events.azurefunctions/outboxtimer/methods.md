# OutboxTimer Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](/LaunchPad/api/rocket.surgery.launchpad.events.azurefunctions.md)
- Type: [OutboxTimer](/LaunchPad/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md)
- Kind: `Methods`
- Members: `1`

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="runasync"></a>
<a id="runasync-timerinfo-cancellationtoken"></a>

## RunAsync(TimerInfo, CancellationToken)

- Name: `RunAsync(TimerInfo, CancellationToken)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.195d34d994e3beef3a1e214a8d2b22e2baac1259/eventing/src/Events.AzureFunctions/OutboxTimer.cs#L37-L42)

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

`Task` -- A task that completes when nothing is left that can be sent now, or when the application stops.
