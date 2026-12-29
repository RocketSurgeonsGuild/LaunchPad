# OutboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Type: [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background service can't be relied on to send. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3589-merge.Sha.e1967ed9dbd5f9b52c8e6cfffe99b2cd4b67b867/src/AzureFunctions.Events/Joints/OutboxTimerJoint.cs#L24-L33)

Register the Service part.

```csharp
public class OutboxTimerJoint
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
