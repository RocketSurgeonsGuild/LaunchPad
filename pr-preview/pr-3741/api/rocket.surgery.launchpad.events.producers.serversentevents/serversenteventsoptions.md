# ServerSentEventsOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-pr.1784`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

How the event hosts over server-sent events treat the clients connected to them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

public sealed class ServerSentEventsOptions
{
    // ...
}
```

## Constructors

- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/constructors.md#constructor)

## Properties

- [ClientBufferCapacity](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#clientbuffercapacity) : `int` `get; set` -- How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events without knowing it; it can connect again. It has to be at least 1.
- [KeepAliveInterval](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#keepaliveinterval) : `TimeSpan` `get; set` -- How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default; `Timeout.InfiniteTimeSpan` sends none.
