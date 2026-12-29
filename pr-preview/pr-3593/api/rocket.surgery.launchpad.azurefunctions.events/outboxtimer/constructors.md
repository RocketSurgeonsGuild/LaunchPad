# OutboxTimer Constructors

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md)
- Kind: `Constructors`
- Members: `1`

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="constructor"></a>
<a id="constructor-ienumerable-ioutboxsender"></a>

## OutboxTimer(IEnumerable<IOutboxSender>)

- Name: `Constructor(IEnumerable<IOutboxSender>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3593-merge.Sha.389bfd6749ab42da7beeed942d985478900b4dd6/src/AzureFunctions.Events/OutboxTimer.cs#L18)

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

```csharp
public sealed class OutboxTimer
{
    public OutboxTimer(
        IEnumerable<IOutboxSender> outboxes)
    {
        // ...
    }
}
```

## Parameters

- `outboxes` (`IEnumerable<IOutboxSender>`)
  The outboxes of the application.

## Remarks

A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run; a run fails only when the database does.
