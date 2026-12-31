# ServerSentEventsClients

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsClients.cs)

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

public abstract class ServerSentEventsClients
{
    // ...
}
```

## Remarks

An event is written once and queued for each client, so publishing never waits for a client. A client whose queue is full is disconnected rather than left to miss an event it can't know about.

## Properties

- [Count](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients/properties.md#count) : `int` `get` -- How many clients are connected.

## Methods

- [ConnectAsync(HttpContext)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients/methods.md#connectasync-httpcontext) : `Task` -- Sends the host's events to a client until it leaves, its token expires, it falls behind or the application stops. One that is over a limit is refused.
