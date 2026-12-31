# EventsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/eventing/src/Foundation.Events/Joints/EventsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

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

- [EventsJoint](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/eventsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.events/eventsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
