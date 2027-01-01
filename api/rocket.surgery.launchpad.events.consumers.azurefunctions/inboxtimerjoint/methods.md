# InboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Type: [InboxTimerJoint](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.1371d30c789ba47a278aa2fad084430eb26d5cca/eventing/src/Events.Consumers.AzureFunctions/Joints/InboxTimerJoint.cs#L19-L22)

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
