# SignalRPusher<THub, TEvent>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Producers.SignalR/SignalRPusher.cs)
- Implements: `IEventPusher<TEvent>`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

public sealed class SignalRPusher<THub, TEvent>
    : Rocket.Surgery.LaunchPad.Events.IEventPusher<TEvent>
    where THub : Hub
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TEvent` -- The event's type.
- `THub` -- The hub of the event host.

## Remarks

The arguments are JSON before SignalR gets them. SignalR writes an argument as the type it finds at run time, and only when it writes to a client, whom it disconnects when that fails; an event is written as the type its host lists, and fails to publish when it can't be.

## Constructors

- [SignalRPusher(IServiceProvider, string)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2/constructors.md#constructor-iserviceprovider-string) -- Takes what it needs from the application's services.

## Properties

- [EventHost](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2/properties.md#eventhost) : `object` `get` -- What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so pushers that are made anew for each scope have to name one that isn't.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
