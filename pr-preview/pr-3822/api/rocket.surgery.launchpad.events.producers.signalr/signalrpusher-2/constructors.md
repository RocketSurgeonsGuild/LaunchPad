# SignalRPusher<THub, TEvent> Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2.md)
- Kind: `Constructors`
- Members: `1`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-iserviceprovider-string"></a>

## SignalRPusher(IServiceProvider, string)

- Name: `Constructor(IServiceProvider, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers.SignalR/SignalRPusher.cs#L41-L52)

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
