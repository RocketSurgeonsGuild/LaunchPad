# SignalRPusher<THub> Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalRPusher<THub>](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-1.md)
- Kind: `Constructors`
- Members: `1`

Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="constructor"></a>
<a id="constructor-ihubcontext-thub-hublifetimemanager-thub-ioptions-jsonoptions-ilogger-signalrpusher-thub-eventhostmetadata"></a>

## SignalRPusher(IHubContext<THub>, HubLifetimeManager<THub>, IOptions<JsonOptions>, ILogger<SignalRPusher<THub>>, EventHostMetadata)

- Name: `Constructor(IHubContext<THub>, HubLifetimeManager<THub>, IOptions<JsonOptions>, ILogger<SignalRPusher<THub>>, EventHostMetadata)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Producers.SignalR/SignalRPusher.cs#L28-L38)

Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

```csharp
public sealed class SignalRPusher<THub>
{
    public SignalRPusher(
        IHubContext<THub> hub,
        HubLifetimeManager<THub> lifetime,
        IOptions<JsonOptions> json,
        ILogger<SignalRPusher<THub>> logger,
        EventHostMetadata host)
    {
        // ...
    }
}
```

## Parameters

- `hub` (`IHubContext<THub>`)
  The hub.
- `lifetime` (`HubLifetimeManager<THub>`)
  What sends to the hub's clients: SignalR itself, or a backplane.
- `json` (`IOptions<JsonOptions>`)
  The application's JSON options, which an event is written with.
- `logger` (`ILogger<SignalRPusher<THub>>`)
  The logger.
- `host` (`EventHostMetadata`)
  The event host.

## Remarks

The arguments are JSON before SignalR gets them. SignalR writes an argument as the type it finds at run time, and only when it writes to a client, whom it disconnects when that fails; an event is written as the type its host lists, and the push fails when it can't be.
