# ServerSentEventsEventHost Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsEventHost](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventseventhost.md)
- Kind: `Methods`
- Members: `1`

Registers the clients of an event host over server-sent events. The code LaunchPad's analyzer writes for the host calls it.

<a id="addclients"></a>
<a id="addclients-iservicecollection"></a>

## AddClients(IServiceCollection)

- Name: `AddClients(IServiceCollection)`
- Modifiers: `static`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsEventHost.cs#L25-L35)

Adds the clients of an event host, and what counts those of all hosts together.

```csharp
public static class ServerSentEventsEventHost
{
    public static IServiceCollection AddClients<TClients>(
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.

## Returns

`IServiceCollection` -- The service collection.
