# EventsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsJoint](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/eventsjoint.md)
- Kind: `Methods`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/Joints/EventsJoint.cs#L19-L22)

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
