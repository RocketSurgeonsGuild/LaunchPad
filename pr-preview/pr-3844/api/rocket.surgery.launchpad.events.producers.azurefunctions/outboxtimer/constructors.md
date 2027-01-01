# OutboxTimer Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md)
- Kind: `Constructors`
- Members: `1`

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="constructor"></a>
<a id="constructor-ienumerable-ioutboxsender-ioutboxmonitor"></a>

## OutboxTimer(IEnumerable<IOutboxSender>, IOutboxMonitor?)

- Name: `Constructor(IEnumerable<IOutboxSender>, IOutboxMonitor?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Producers.AzureFunctions/OutboxTimer.cs#L18)

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

```csharp
public sealed class OutboxTimer
{
    public OutboxTimer(
        IEnumerable<IOutboxSender> outboxes,
        IOutboxMonitor? monitor = null)
    {
        // ...
    }
}
```

## Parameters

- `outboxes` (`IEnumerable<IOutboxSender>`)
  The outboxes of the application.
- `monitor` (`IOutboxMonitor?`) `optional`
  Counts what is in them for the metrics. An application without an outbox has none.

## Remarks

A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run, and the run ends with a warning that names it; a run fails only when the database does. It deletes the refused events that are too old, too, and counts what is in the outboxes for the metrics, which the background services of other applications do.
