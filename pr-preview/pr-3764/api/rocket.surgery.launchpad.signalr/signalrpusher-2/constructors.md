# SignalRPusher<THub, TEvent> Constructors

- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.signalr.md)
- Type: [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.signalr/signalrpusher-2.md)
- Kind: `Constructors`
- Members: `1`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-iserviceprovider-string"></a>

## SignalRPusher(IServiceProvider, string)

- Name: `Constructor(IServiceProvider, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/SignalR/SignalRPusher.cs#L43-L54)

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
