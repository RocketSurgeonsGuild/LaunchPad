# OutboxTimerJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Type: [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint.md)
- Kind: `Methods`
- Members: `1`

Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md), and takes the background services of the outbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers.AzureFunctions/Joints/OutboxTimerJoint.cs#L19-L22)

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
