# EventsJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventsJoint](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.producers/eventsjoint.md)
- Kind: `Constructors`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## EventsJoint

- Name: `Constructor`

```csharp
public sealed class EventsJoint
{
    public EventsJoint()
    {
        // ...
    }
}
```
