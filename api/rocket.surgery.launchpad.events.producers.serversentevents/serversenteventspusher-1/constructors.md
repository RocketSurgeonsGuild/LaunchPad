# ServerSentEventsPusher<TClients> Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients>](/LaunchPad/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1.md)
- Kind: `Constructors`
- Members: `1`

Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-tclients-eventhostmetadata"></a>

## ServerSentEventsPusher(TClients, EventHostMetadata)

- Name: `Constructor(TClients, EventHostMetadata)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L13)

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
