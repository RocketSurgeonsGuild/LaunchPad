# ServerSentEventsPusher<TClients> Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients>](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1.md)
- Kind: `Constructors`
- Members: `1`

Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-tclients-eventhostmetadata"></a>

## ServerSentEventsPusher(TClients, EventHostMetadata)

- Name: `Constructor(TClients, EventHostMetadata)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L13)

Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

```csharp
public sealed class ServerSentEventsPusher<TClients>
{
    public ServerSentEventsPusher(
        TClients clients,
        EventHostMetadata host)
    {
        // ...
    }
}
```

## Parameters

- `clients` (`TClients`)
  The clients of the event host.
- `host` (`EventHostMetadata`)
  The event host.
