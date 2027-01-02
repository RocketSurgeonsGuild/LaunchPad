# InboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Type: [InboxTimerJoint](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers.AzureFunctions/Joints/InboxTimerJoint.cs#L19-L22)

Register the Service part.

```csharp
public sealed class InboxTimerJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
