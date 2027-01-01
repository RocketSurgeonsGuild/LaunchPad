# OutboxTimer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Producers.AzureFunctions/OutboxTimer.cs)

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions;

public sealed class OutboxTimer
{
    // ...
}
```

## Remarks

A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run, and the run ends with a warning that names it; a run fails only when the database does. It deletes the refused events that are too old, too, and counts what is in the outboxes for the metrics, which the background services of other applications do.

## Constructors

- [OutboxTimer(IEnumerable<IOutboxSender>, IOutboxMonitor?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/constructors.md#constructor-ienumerable-ioutboxsender-ioutboxmonitor) -- The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

## Methods

- [RunAsync(TimerInfo, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/methods.md#runasync-timerinfo-cancellationtoken) : `Task` -- Sends what waits, and counts what is left.

## Fields

- [FunctionName](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#functionname) : `string` `static` -- The function's name.
- [ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting) : `string` `static` -- The application setting that holds the schedule, an NCRONTAB expression such as `0 * * * * *` for every minute.
