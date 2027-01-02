# OutboxTimerJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Type: [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint.md)
- Kind: `Constructors`
- Members: `1`

Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md), and takes the background services of the outbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## OutboxTimerJoint

- Name: `Constructor`

```csharp
public sealed class OutboxTimerJoint
{
    public OutboxTimerJoint()
    {
        // ...
    }
}
```
