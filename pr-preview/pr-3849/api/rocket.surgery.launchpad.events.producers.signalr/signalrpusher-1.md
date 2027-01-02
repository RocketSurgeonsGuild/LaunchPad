# SignalRPusher<THub>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers.SignalR/SignalRPusher.cs)
- Implements: `IEventPushTransport`

Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

public sealed class SignalRPusher<THub>
    : Rocket.Surgery.LaunchPad.Events.IEventPushTransport
    where THub : Hub
{
    // ...
}
```

## Type Parameters

- `THub` -- The hub of the event host.

## Remarks

The arguments are JSON before SignalR gets them. SignalR writes an argument as the type it finds at run time, and only when it writes to a client, whom it disconnects when that fails; an event is written as the type its host lists, and the push fails when it can't be.

## Constructors

- [SignalRPusher(IHubContext<THub>, HubLifetimeManager<THub>, IOptions<JsonOptions>, ILogger<SignalRPusher<THub>>, EventHostMetadata)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-1/constructors.md#constructor-ihubcontext-thub-hublifetimemanager-thub-ioptions-jsonoptions-ilogger-signalrpusher-thub-eventhostmetadata) -- Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

## Methods

- [CanPush](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-1/methods.md#canpush) : `bool` -- Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.
- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-1/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
