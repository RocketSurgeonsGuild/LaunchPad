# OutboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](/LaunchPad/api/rocket.surgery.launchpad.events.azurefunctions.md)
- Type: [OutboxTimerJoint](/LaunchPad/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background services can't be relied on. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/eventing/src/Events.AzureFunctions/Joints/OutboxTimerJoint.cs#L21-L36)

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
