# OutboxTimerJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.azurefunctions.md)
- Type: [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimerjoint.md)
- Kind: `Constructors`
- Members: `1`

Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background services can't be relied on. Implements the `Joints.IServiceJoint`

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
