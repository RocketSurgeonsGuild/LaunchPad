# EventsJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.md)
- Type: [EventsJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/eventsjoint.md)
- Kind: `Constructors`
- Members: `1`

A joint that registers the [IEventPublisher](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`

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
