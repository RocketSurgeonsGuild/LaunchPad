# EventsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsJoint](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventsjoint.md)
- Kind: `Methods`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ca8c1a08b4af8b6658684fe859ba9c4a78ea6062/src/Foundation.Events/Joints/EventsJoint.cs#L19-L22)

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
