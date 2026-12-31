# SignalRPusher<THub, TEvent>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.signalr.md)
- Version: `2.0.1-pr.1521`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/eventing/src/SignalR/SignalRPusher.cs)
- Implements: `IEventPusher<TEvent>`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.SignalR;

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

- [SignalRPusher(IServiceProvider, string)](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.signalr/signalrpusher-2/constructors.md#constructor-iserviceprovider-string) -- Takes what it needs from the application's services.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.signalr/signalrpusher-2/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` -- Pushes an event to the clients that are connected now.
