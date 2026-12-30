# ServerSentEventsClients Methods

- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.serversentevents.md)
- Type: [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md)
- Kind: `Methods`
- Members: `1`

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

<a id="connectasync"></a>
<a id="connectasync-httpcontext"></a>

## ConnectAsync(HttpContext)

- Name: `ConnectAsync(HttpContext)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3692-merge.Sha.5c7c7996ae17ecf6039525745f3ea8fbece04531/src/ServerSentEvents/ServerSentEventsClients.cs#L72-L91)

Sends the host's events to a client until it leaves, falls behind or the application stops.

```csharp
public abstract class ServerSentEventsClients
{
    public Task ConnectAsync(
        HttpContext context)
    {
        // ...
    }
}
```

## Parameters

- `context` (`HttpContext`)
  The client's request.

## Returns

`Task` -- A task that completes when the client is gone.
