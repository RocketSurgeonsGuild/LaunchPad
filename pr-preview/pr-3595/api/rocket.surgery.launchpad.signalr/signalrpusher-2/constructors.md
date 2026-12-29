# SignalRPusher<THub, TEvent> Constructors

- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3595/api/rocket.surgery.launchpad.signalr.md)
- Type: [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3595/api/rocket.surgery.launchpad.signalr/signalrpusher-2.md)
- Kind: `Constructors`
- Members: `1`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-iserviceprovider-string"></a>

## SignalRPusher(IServiceProvider, string)

- Name: `Constructor(IServiceProvider, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3595-merge.Sha.c25c239339ee8fe0ac6081a89ae6ff3d6cd90a49/src/SignalR/SignalRPusher.cs#L43-L54)

Takes what it needs from the application's services.

```csharp
public sealed class SignalRPusher<THub, TEvent>
{
    public SignalRPusher<THub, SignalRPusher(IServiceProvider services, string name)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  The application's services.
- `name` (`string`)
  The event's name on the wire.
