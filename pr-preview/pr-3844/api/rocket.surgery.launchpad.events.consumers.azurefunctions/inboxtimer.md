# InboxTimer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Consumers.AzureFunctions/InboxTimer.cs)

The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions;

public sealed class InboxTimer
{
    // ...
}
```

## Remarks

A run deletes the events that were handled longer ago than `InboxOptions.Retention`. Another instance that does the same at once, such as the background service of a web application on the same database, does no harm. A run fails only when the database does. It counts what is in the inboxes for the metrics, too.

## Constructors

- [InboxTimer(IEnumerable<IInboxCleaner>, IInboxMonitor?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/constructors.md#constructor-ienumerable-iinboxcleaner-iinboxmonitor) -- The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

## Methods

- [RunAsync(TimerInfo, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/methods.md#runasync-timerinfo-cancellationtoken) : `Task` -- Cleans the inboxes, and counts what is left.

## Fields

- [FunctionName](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#functionname) : `string` `static` -- The function's name.
- [ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting) : `string` `static` -- The application setting that holds the schedule, an NCRONTAB expression such as `0 0 * * * *` for every hour.
