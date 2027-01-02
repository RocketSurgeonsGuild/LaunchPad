# EventsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventsJoint](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/eventsjoint.md)
- Kind: `Methods`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) and the [IEventPusher](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers/ieventpusher.md), so any code can publish or push an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers/Joints/EventsJoint.cs#L19-L22)

Register the Service part.

```csharp
public sealed class EventsJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
