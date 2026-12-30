# OutboxTimerJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Version: `2.0.1-pr.1675`
- Namespace: `Rocket.Surgery.LaunchPad.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/eventing/src/AzureFunctions.Events/Joints/OutboxTimerJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background service can't be relied on. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureFunctions.Joints;

public sealed class OutboxTimerJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

An application that is always on can set `OutboxOptions.SendInBackground` and `InboxOptions.CleanInBackground` to have both.

## Constructors

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimerjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimerjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
