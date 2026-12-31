# OutboxTimer Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.events.azurefunctions.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md)
- Kind: `Constructors`
- Members: `1`

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="constructor"></a>
<a id="constructor-ienumerable-ioutboxsender-ienumerable-iinboxcleaner"></a>

## OutboxTimer(IEnumerable<IOutboxSender>, IEnumerable<IInboxCleaner>)

- Name: `Constructor(IEnumerable<IOutboxSender>, IEnumerable<IInboxCleaner>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3806-merge.Sha.181f99985af6ed6790984798182fc3a4d8262c47/eventing/src/Events.AzureFunctions/OutboxTimer.cs#L17)

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

```csharp
public sealed class OutboxTimer
{
    public OutboxTimer(
        IEnumerable<IOutboxSender> outboxes,
        IEnumerable<IInboxCleaner> inboxes)
    {
        // ...
    }
}
```

## Parameters

- `outboxes` (`IEnumerable<IOutboxSender>`)
  The outboxes of the application.
- `inboxes` (`IEnumerable<IInboxCleaner>`)
  The inboxes of the application.

## Remarks

A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run; a run fails only when the database does.
