# OutboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Type: [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md), and takes the background services of the outbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers.AzureFunctions/Joints/OutboxTimerJoint.cs#L19-L22)

Register the Service part.

```csharp
public sealed class OutboxTimerJoint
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
