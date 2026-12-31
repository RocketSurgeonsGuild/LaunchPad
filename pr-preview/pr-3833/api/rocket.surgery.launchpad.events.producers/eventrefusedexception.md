# EventRefusedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1575`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/eventing/src/Events.Producers/EventRefusedException.cs)
- Inherits: `Exception`

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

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

- [EventRefusedException(string, Exception?)](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.producers/eventrefusedexception/constructors.md#constructor-string-exception) -- An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.
