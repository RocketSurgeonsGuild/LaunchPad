# ServerSentEventsPusher<TClients>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-beta.754`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs)
- Implements: `IEventPushTransport`

Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

public sealed class ServerSentEventsPusher<TClients>
    : Rocket.Surgery.LaunchPad.Events.IEventPushTransport
    where TClients : ServerSentEventsClients
{
    // ...
}
```

## Type Parameters

- `TClients` -- The clients of the event host.

## Constructors

- [ServerSentEventsPusher(TClients, EventHostMetadata)](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1/constructors.md#constructor-tclients-eventhostmetadata) -- Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

## Methods

- [CanPush](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1/methods.md#canpush) : `bool` -- Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.
- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
