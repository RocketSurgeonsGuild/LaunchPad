# ServerSentEventsOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.serversentevents.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/eventing/src/ServerSentEvents/ServerSentEventsOptions.cs)

How the event hosts over server-sent events treat the clients connected to them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents;

public sealed class ServerSentEventsOptions
{
    // ...
}
```

## Constructors

- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions/constructors.md#constructor)

## Properties

- [ClientBufferCapacity](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions/properties.md#clientbuffercapacity) : `int` `get; set` -- How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events without knowing it; it can connect again. It has to be at least 1.
- [KeepAliveInterval](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions/properties.md#keepaliveinterval) : `TimeSpan` `get; set` -- How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default; `Timeout.InfiniteTimeSpan` sends none.
