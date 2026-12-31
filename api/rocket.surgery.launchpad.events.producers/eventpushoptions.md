# EventPushOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.717`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.cb15cc389be1b7cd43978a9e171744795ee126fe/eventing/src/Events.Producers/EventPushOptions.cs)

How the events of committed changes are pushed to connected clients, which happens in the background.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventPushOptions
{
    // ...
}
```

## Constructors

- [EventPushOptions](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventpushoptions/constructors.md#constructor)

## Properties

- [QueueSize](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventpushoptions/properties.md#queuesize) : `int` `get; set` -- How many events can wait to be pushed by one event host, 1000 by default. An event that finds the queue full is not pushed, and logged as a warning. A commit hands over all of its events at once, so make this larger than the most events one commit has.
- [StopTimeout](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventpushoptions/properties.md#stoptimeout) : `TimeSpan` `get; set` -- How long an application that stops waits for the events that are still to be pushed, five seconds by default. It is part of the host's own `ShutdownTimeout`.
