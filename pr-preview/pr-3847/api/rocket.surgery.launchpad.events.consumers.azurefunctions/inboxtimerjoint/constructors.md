# InboxTimerJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Type: [InboxTimerJoint](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint.md)
- Kind: `Constructors`
- Members: `1`

Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## InboxTimerJoint

- Name: `Constructor`

```csharp
public sealed class InboxTimerJoint
{
    public InboxTimerJoint()
    {
        // ...
    }
}
```
