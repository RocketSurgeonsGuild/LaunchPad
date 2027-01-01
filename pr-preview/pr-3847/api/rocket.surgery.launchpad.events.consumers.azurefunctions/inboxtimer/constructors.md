# InboxTimer Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Type: [InboxTimer](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md)
- Kind: `Constructors`
- Members: `1`

The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

<a id="constructor"></a>
<a id="constructor-ienumerable-iinboxcleaner-iinboxmonitor"></a>

## InboxTimer(IEnumerable<IInboxCleaner>, IInboxMonitor?)

- Name: `Constructor(IEnumerable<IInboxCleaner>, IInboxMonitor?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Consumers.AzureFunctions/InboxTimer.cs#L17)

The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

```csharp
public sealed class InboxTimer
{
    public InboxTimer(
        IEnumerable<IInboxCleaner> inboxes,
        IInboxMonitor? monitor = null)
    {
        // ...
    }
}
```

## Parameters

- `inboxes` (`IEnumerable<IInboxCleaner>`)
  The inboxes of the application.
- `monitor` (`IInboxMonitor?`) `optional`
  Counts what is in them for the metrics. An application without an inbox has none.

## Remarks

A run deletes the events that were handled longer ago than `InboxOptions.Retention`. Another instance that does the same at once, such as the background service of a web application on the same database, does no harm. A run fails only when the database does. It counts what is in the inboxes for the metrics, too.
