# ServerSentEventsPusher<TClients, TEvent> Constructors

- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2.md)
- Kind: `Constructors`
- Members: `1`

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-tclients-string"></a>

## ServerSentEventsPusher(TClients, string)

- Name: `Constructor(TClients, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3695-merge.Sha.6689e3fcbca95ec7f9d08516a79d0a72d079dd71/src/ServerSentEvents/ServerSentEventsPusher.cs#L16)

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
