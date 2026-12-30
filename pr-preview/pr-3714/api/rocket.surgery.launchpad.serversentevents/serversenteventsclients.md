# ServerSentEventsClients

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents.md)
- Version: `2.0.1-pr.1655`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.3082c7062c1bd79b5c4ccd6ef5d5cfc49a5e190d/eventing/src/ServerSentEvents/ServerSentEventsClients.cs)

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents;

public abstract class ServerSentEventsClients
{
    // ...
}
```

## Remarks

An event is written once and queued for each client, so publishing never waits for a client. A client whose queue is full is disconnected rather than left to miss an event it can't know about.

## Properties

- [Count](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients/properties.md#count) : `int` `get` -- How many clients are connected.

## Methods

- [ConnectAsync(HttpContext)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients/methods.md#connectasync-httpcontext) : `Task` -- Sends the host's events to a client until it leaves, falls behind or the application stops.
