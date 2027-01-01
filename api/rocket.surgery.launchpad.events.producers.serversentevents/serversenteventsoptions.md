# ServerSentEventsOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-beta.753`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.1371d30c789ba47a278aa2fad084430eb26d5cca/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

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

- [ServerSentEventsOptions](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/constructors.md#constructor)

## Properties

- [ClientBufferCapacity](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#clientbuffercapacity) : `int` `get; set` -- How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events without knowing it; it can connect again. It has to be at least 1.
- [CloseOnAuthenticationExpiration](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#closeonauthenticationexpiration) : `bool` `get; set` -- Whether a client's stream ends when its token or sign-in expires, as it does by default. It can connect again with a new one. A host that allows anonymous clients ends none.
- [KeepAliveInterval](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#keepaliveinterval) : `TimeSpan` `get; set` -- How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default; `Timeout.InfiniteTimeSpan` sends none.
- [MaxConnections](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#maxconnections) : `int?` `get; set` -- How many streams all clients together can have from the event hosts of this instance over server-sent events, 10,000 by default, or null for any number. One more is answered with 503. It has to be at least 1.
- [MaxConnectionsPerUser](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#maxconnectionsperuser) : `int?` `get; set` -- How many streams one user can have from the event hosts of this instance over server-sent events, 100 by default, or null for any number. One more is answered with 429. Streams without a user ID count only for [ServerSentEventsOptions.MaxConnections](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#maxconnections). It has to be at least 1.
