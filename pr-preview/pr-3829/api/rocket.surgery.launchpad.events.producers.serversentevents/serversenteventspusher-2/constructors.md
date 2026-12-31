# ServerSentEventsPusher<TClients, TEvent> Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2.md)
- Kind: `Constructors`
- Members: `1`

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-tclients-string"></a>

## ServerSentEventsPusher(TClients, string)

- Name: `Constructor(TClients, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L14)

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

```csharp
public sealed class ServerSentEventsPusher<TClients, TEvent>
{
    public ServerSentEventsPusher<TClients, ServerSentEventsPusher(TClients clients, string name)
    {
        // ...
    }
}
```

## Parameters

- `clients` (`TClients`)
  The clients of the event host.
- `name` (`string`)
  The event's name on the wire.
