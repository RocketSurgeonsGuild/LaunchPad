# OutboxTimer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Version: `2.0.1-beta.685`
- Namespace: `Rocket.Surgery.LaunchPad.AzureFunctions.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/AzureFunctions.Events/OutboxTimer.cs)

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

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

- [OutboxTimer(IEnumerable<IOutboxSender>, IEnumerable<IInboxCleaner>)](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/constructors.md#constructor-ienumerable-ioutboxsender-ienumerable-iinboxcleaner) -- The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

## Methods

- [RunAsync(TimerInfo, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/methods.md#runasync-timerinfo-cancellationtoken) : `Task` -- Sends what waits, and cleans the inboxes.

## Fields

- [FunctionName](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#functionname) : `string` `static` -- The function's name.
- [ScheduleSetting](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting) : `string` `static` -- The application setting that holds the schedule, an NCRONTAB expression such as `0 * * * * *` for every minute.
