# EventRefusedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1586`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3708-merge.Sha.36dddf034920cb443b84d1c6ee411d272e9d36e3/eventing/src/Foundation.Events/EventRefusedException.cs)
- Inherits: `Exception`

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventRefusedException
    : System.Exception
{
    // ...
}
```

## Constructors

- [EventRefusedException(string, Exception?)](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/eventrefusedexception/constructors.md#constructor-string-exception) -- An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.
