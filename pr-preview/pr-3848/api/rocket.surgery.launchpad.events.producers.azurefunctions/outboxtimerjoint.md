# OutboxTimerJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.AzureFunctions/Joints/OutboxTimerJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md), and takes the background services of the outbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions.Joints;

public sealed class OutboxTimerJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
