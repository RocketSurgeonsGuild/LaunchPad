# ServerSentEventsPusher<TClients, TEvent>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.serversentevents.md)
- Version: `2.0.1-pr.1482`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3605-merge.Sha.c57c802077fb94a0b9fcc09a8f5fb0a2b0619a45/src/ServerSentEvents/ServerSentEventsPusher.cs)
- Implements: `IEventPusher<TEvent>`

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents;

public sealed class ServerSentEventsPusher<TClients, TEvent>
    : Rocket.Surgery.LaunchPad.Events.IEventPusher<TEvent>
    where TClients : ServerSentEventsClients
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TClients` -- The clients of the event host.
- `TEvent` -- The event's type.

## Constructors

- [ServerSentEventsPusher(TClients, string)](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2/constructors.md#constructor-tclients-string) -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
