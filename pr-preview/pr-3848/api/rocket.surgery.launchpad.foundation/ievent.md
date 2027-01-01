# IEvent

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/foundation/src/Foundation/Events/IEvent.cs)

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

A type gets it from `[Event]`: LaunchPad's analyzer writes it into a part of the type, so the type and those it is nested in are `partial`. A type that implements [IEvent.EventName](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/ievent/properties.md#eventname) itself keeps what it says, which has to be the name `[Event]` gives it.

## Properties

- [EventName](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/ievent/properties.md#eventname) : `string` `static` `abstract` `get` -- The event's name on every transport: the `Name` of its `[Event]`, or the type's name with the names of the types it is nested in before it.
