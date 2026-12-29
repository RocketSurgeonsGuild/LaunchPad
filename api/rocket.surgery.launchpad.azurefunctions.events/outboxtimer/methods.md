# OutboxTimer Methods

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Type: [OutboxTimer](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md)
- Kind: `Methods`
- Members: `1`

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="runasync"></a>
<a id="runasync-timerinfo-cancellationtoken"></a>

## RunAsync(TimerInfo, CancellationToken)

- Name: `RunAsync(TimerInfo, CancellationToken)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.cfee52fc61008605b78cc1313e671493271cb71f/src/AzureFunctions.Events/OutboxTimer.cs#L38)

Sends what waits.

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
