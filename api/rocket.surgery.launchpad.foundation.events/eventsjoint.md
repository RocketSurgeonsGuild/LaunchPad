# EventsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/Foundation.Events/Joints/EventsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

A joint that registers the [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Joints;

public class EventsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

The event hosts themselves are registered by the `LaunchPadEventHostsJoint` template, in each project that declares them.

## Constructors

- [EventsJoint](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
