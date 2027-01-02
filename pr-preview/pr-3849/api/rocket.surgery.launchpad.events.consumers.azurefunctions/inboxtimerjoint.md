# InboxTimerJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers.AzureFunctions/Joints/InboxTimerJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints;

public sealed class InboxTimerJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [InboxTimerJoint](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
