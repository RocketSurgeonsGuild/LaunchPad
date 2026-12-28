# EventsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventsJoint](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation/eventsjoint.md)
- Kind: `Methods`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3539-merge.Sha.9aa858b4ff85d6c86ebbe6371a9adac3d47bd4b1/src/Foundation/Joints/EventsJoint.cs#L21-L24)

Register the Service part.

```csharp
public class EventsJoint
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
