# IEvent

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Events/IEvent.cs)

Something that happened, which an application publishes and its event hosts send.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEvent
{
    // ...
}
```

## Remarks

A type gets it from `[Event]`: LaunchPad's analyzer writes it into a part of the type, so the type and those it is nested in are `partial`. A type that implements [IEvent.EventName](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/ievent/properties.md#eventname) itself keeps what it says, which has to be the name `[Event]` gives it.

## Properties

- [EventName](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/ievent/properties.md#eventname) : `string` `static` `abstract` `get` -- The event's name on every transport: the `Name` of its `[Event]`, or the type's name with the names of the types it is nested in before it.
