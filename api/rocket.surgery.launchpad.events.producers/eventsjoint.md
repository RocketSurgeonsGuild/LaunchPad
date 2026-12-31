# EventsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.721`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.b4e4a20ca9a0be03694e039be1f4adc79db64726/eventing/src/Events.Producers/Joints/EventsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

A joint that registers the [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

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

- [EventsJoint](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
