# InboxTimerJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers.AzureFunctions/Joints/InboxTimerJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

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

- [InboxTimerJoint](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
