# ServerSentEventsClients Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients.md)
- Kind: `Methods`
- Members: `1`

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

<a id="connectasync"></a>
<a id="connectasync-httpcontext"></a>

## ConnectAsync(HttpContext)

- Name: `ConnectAsync(HttpContext)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsClients.cs#L77-L117)

Sends the host's events to a client until it leaves, its token expires, it falls behind or the application stops. One that is over a limit is refused.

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
