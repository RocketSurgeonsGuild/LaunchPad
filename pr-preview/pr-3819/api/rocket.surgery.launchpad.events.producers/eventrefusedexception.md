# EventRefusedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.Producers/EventRefusedException.cs)
- Inherits: `Exception`

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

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

- [EventRefusedException(string, Exception?)](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers/eventrefusedexception/constructors.md#constructor-string-exception) -- An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.
