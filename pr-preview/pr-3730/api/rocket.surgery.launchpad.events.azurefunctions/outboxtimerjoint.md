# OutboxTimerJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.azurefunctions.md)
- Version: `2.0.1-pr.1760`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/eventing/src/Events.AzureFunctions/Joints/OutboxTimerJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background services can't be relied on. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AzureFunctions.Joints;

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

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimerjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimerjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
