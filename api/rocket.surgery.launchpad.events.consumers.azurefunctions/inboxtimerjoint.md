# InboxTimerJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Version: `2.0.1-beta.756`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.5c411190f96da11015781f9228e881f95e141928/eventing/src/Events.Consumers.AzureFunctions/Joints/InboxTimerJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`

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

- [InboxTimerJoint](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
