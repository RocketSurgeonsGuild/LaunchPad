# OutboxTimer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AzureFunctions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3837-merge.Sha.5a342e3c4802c064c5c717d0a5a555ec2b462d03/eventing/src/Events.AzureFunctions/OutboxTimer.cs)

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AzureFunctions;

public sealed class OutboxTimer
{
    // ...
}
```

## Remarks

A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run, and the run ends with a warning that names it; a run fails only when the database does. It deletes the refused events that are too old, too.

## Constructors

- [OutboxTimer(IEnumerable<IOutboxSender>, IEnumerable<IInboxCleaner>)](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/constructors.md#constructor-ienumerable-ioutboxsender-ienumerable-iinboxcleaner) -- The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

## Methods

- [RunAsync(TimerInfo, CancellationToken)](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/methods.md#runasync-timerinfo-cancellationtoken) : `Task` -- Sends what waits, and cleans the inboxes.

## Fields

- [FunctionName](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#functionname) : `string` `static` -- The function's name.
- [ScheduleSetting](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting) : `string` `static` -- The application setting that holds the schedule, an NCRONTAB expression such as `0 * * * * *` for every minute.
