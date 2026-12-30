# EventsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.md)
- Type: [EventsJoint](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/eventsjoint.md)
- Kind: `Methods`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events/Joints/EventsJoint.cs#L19-L22)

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
