# OutboxTimer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Version: `2.0.1-pr.1453`
- Namespace: `Rocket.Surgery.LaunchPad.AzureFunctions.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3562-merge.Sha.71a03d28916172028d428bb2a1a46f3cd368672d/src/AzureFunctions.Events/OutboxTimer.cs)

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureFunctions.Events;

public sealed class OutboxTimer
{
    // ...
}
```

## Remarks

A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run; a run fails only when the database does.

## Constructors

- [OutboxTimer(IEnumerable<IOutboxSender>)](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/constructors.md#constructor-ienumerable-ioutboxsender) -- The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

## Methods

- [RunAsync(TimerInfo, CancellationToken)](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/methods.md#runasync-timerinfo-cancellationtoken) : `Task` -- Sends what waits.

## Fields

- [FunctionName](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#functionname) : `string` `static` -- The function's name.
- [ScheduleSetting](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting) : `string` `static` -- The application setting that holds the schedule, an NCRONTAB expression such as `0 * * * * *` for every minute.
