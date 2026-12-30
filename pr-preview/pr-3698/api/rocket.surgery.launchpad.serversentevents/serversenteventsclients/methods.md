# ServerSentEventsClients Methods

- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.serversentevents.md)
- Type: [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md)
- Kind: `Methods`
- Members: `1`

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

<a id="connectasync"></a>
<a id="connectasync-httpcontext"></a>

## ConnectAsync(HttpContext)

- Name: `ConnectAsync(HttpContext)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3698-merge.Sha.6913ef11879b20e5be0e4b2e21931f1c1d6c20f3/src/ServerSentEvents/ServerSentEventsClients.cs#L72-L91)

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
