# EventsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1717`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events/Joints/EventsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Joints;

public sealed class EventsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

The event hosts themselves are registered by the `LaunchPadEventHostsJoint` template, in each project that declares them.

## Constructors

- [EventsJoint](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/eventsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/eventsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
