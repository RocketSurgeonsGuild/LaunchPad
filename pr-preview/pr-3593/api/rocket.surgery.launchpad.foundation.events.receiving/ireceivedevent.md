# IReceivedEvent

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Version: `2.0.1-pr.1473`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3593-merge.Sha.389bfd6749ab42da7beeed942d985478900b4dd6/src/Foundation.Events.Receiving/IReceivedEvent.cs)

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

- [DeliveryCount](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#deliverycount) : `int` `abstract` `get` -- How often the event was delivered, this delivery included: 1 for the first.
- [Id](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#id) : `string` `abstract` `get` -- The ID of the publish, the same for every delivery of the event. It is unique for one [IReceivedEvent.Source](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#source).
- [Source](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#source) : `string?` `abstract` `get` -- Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.
- [Time](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#time) : `DateTimeOffset?` `abstract` `get` -- When the event was published, or null when the message doesn't say it.
