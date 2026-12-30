# EventRefusedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1505`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3698-merge.Sha.6913ef11879b20e5be0e4b2e21931f1c1d6c20f3/src/Foundation.Events/EventRefusedException.cs)
- Inherits: `Exception`

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.foundation.events/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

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

- [EventRefusedException(string, Exception?)](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.foundation.events/eventrefusedexception/constructors.md#constructor-string-exception) -- An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.foundation.events/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.
