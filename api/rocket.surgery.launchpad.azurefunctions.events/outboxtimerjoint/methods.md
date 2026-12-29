# OutboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Type: [OutboxTimerJoint](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.e19d6e7115f6a7549e05eff1b50932a0b45df7df/src/AzureFunctions.Events/Joints/OutboxTimerJoint.cs#L24-L39)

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
