# ServerSentEventsPusher<TClients>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs)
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

- [ServerSentEventsPusher(TClients, EventHostMetadata)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1/constructors.md#constructor-tclients-eventhostmetadata) -- Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

## Methods

- [CanPush](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1/methods.md#canpush) : `bool` -- Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.
- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
