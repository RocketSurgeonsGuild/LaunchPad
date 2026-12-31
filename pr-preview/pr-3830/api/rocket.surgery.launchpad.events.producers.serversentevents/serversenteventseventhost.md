# ServerSentEventsEventHost

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-pr.1558`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3830-merge.Sha.1a61fa84154b543f7294911efabca922c99cd524/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsEventHost.cs)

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

- [AddClients(IServiceCollection)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventseventhost/methods.md#addclients-iservicecollection) : `IServiceCollection` `static` -- Adds the clients of an event host, and what counts those of all hosts together.
