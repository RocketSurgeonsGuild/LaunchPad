# EventsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1753`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3728-merge.Sha.d40025fabd5301ae769ae9dfe277ffd93fba6b0f/eventing/src/Events.Producers/Joints/EventsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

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

- [EventsJoint](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.producers/eventsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.producers/eventsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
