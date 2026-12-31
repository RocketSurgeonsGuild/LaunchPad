# ServerSentEventsPusher<TClients, TEvent>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs)
- Implements: `IEventPusher<TEvent>`

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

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

- [ServerSentEventsPusher(TClients, string)](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2/constructors.md#constructor-tclients-string) -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

## Properties

- [EventHost](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2/properties.md#eventhost) : `object` `get` -- What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so pushers that are made anew for each scope have to name one that isn't.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
