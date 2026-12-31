# IReceivedEvent

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1572`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3832-merge.Sha.4a22a25bc9681faa9dfdd1a0726ff65176030c8d/eventing/src/Events.Consumers/IReceivedEvent.cs)

What every `Events.Received`1` knows about its message, whatever the event. A Keryx behavior that is only for received events constrains its request to it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IReceivedEvent
{
    // ...
}
```

## Properties

- [DeliveryCount](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#deliverycount) : `int` `abstract` `get` -- How often the event was delivered, this delivery included: 1 for the first.
- [Id](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#id) : `string` `abstract` `get` -- The ID of the publish, the same for every delivery of the event. It is unique for one [IReceivedEvent.Source](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#source).
- [Source](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#source) : `string?` `abstract` `get` -- Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.
- [Subscription](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#subscription) : `string?` `abstract` `get` -- The subscription the event was received from, as the event host that receives it names it, or null when no event host did.
- [Time](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/ireceivedevent/properties.md#time) : `DateTimeOffset?` `abstract` `get` -- When the event was published, or null when the message doesn't say it.
