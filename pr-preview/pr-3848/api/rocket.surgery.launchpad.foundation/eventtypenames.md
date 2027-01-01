# EventTypeNames

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/foundation/src/Foundation/Events/EventTypeNames.cs)

Names the closed types of a generic event, which LaunchPad's analyzer doesn't know where the event is declared. The code it writes calls it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventTypeNames
{
    // ...
}
```

## Methods

- [Of(Type)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/eventtypenames/methods.md#of-type) : `string` `static` -- The name of an event without a name of its own: `ChangedOfRocket` for `Changed<Rocket>`, as an event host lists it.
