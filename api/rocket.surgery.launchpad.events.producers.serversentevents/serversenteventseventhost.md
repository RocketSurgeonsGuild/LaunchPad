# ServerSentEventsEventHost

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-beta.742`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.d981eb1c0cbf9a74142b3328ebe5ab4d3207cf14/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsEventHost.cs)

Registers the clients of an event host over server-sent events. The code LaunchPad's analyzer writes for the host calls it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

public static class ServerSentEventsEventHost
{
    // ...
}
```

## Methods

- [AddClients(IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventseventhost/methods.md#addclients-iservicecollection) : `IServiceCollection` `static` -- Adds the clients of an event host, and what counts those of all hosts together.
