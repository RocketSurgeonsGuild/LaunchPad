# EventPublishOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventPublishOptions](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/eventpublishoptions.md)
- Kind: `Constructors`
- Members: `1`

How one event is published. There are no settings yet: the parameter is there so that a later version can add some, such as a session or a delay, without changing [IEventPublisher](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), which applications implement and mock.

<a id="constructor"></a>

## EventPublishOptions

- Name: `Constructor`

```csharp
public sealed class EventPublishOptions
{
    public EventPublishOptions()
    {
        // ...
    }
}
```
