# SignalREventHost Methods

- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.signalr.md)
- Type: [SignalREventHost](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.signalr/signalreventhost.md)
- Kind: `Methods`
- Members: `2`

Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.

<a id="addhub"></a>
<a id="addhub-iservicecollection"></a>

## AddHub(IServiceCollection)

- Name: `AddHub(IServiceCollection)`
- Modifiers: `static`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3538-merge.Sha.19daf0489b91c128382b98f83bc8e875db8e93c6/src/SignalR/SignalREventHost.cs#L35-L42)

Adds SignalR with the application's JSON contexts, and lets the clients of the hub speak JSON, and MessagePack in an application that adds SignalR's MessagePack protocol: an event can be written as either.

```csharp
public static class SignalREventHost
{
    public static IServiceCollection AddHub<THub>(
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

<a id="maphub"></a>
<a id="maphub-iendpointroutebuilder-string-eventhostmetadata-action-httpconnectiondispatcheroptions"></a>

## MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)

- Name: `MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)`
- Modifiers: `static`
- Returns: `IEndpointConventionBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3538-merge.Sha.19daf0489b91c128382b98f83bc8e875db8e93c6/src/SignalR/SignalREventHost.cs#L74-L86)

Maps the hub of an event host.

```csharp
public static class SignalREventHost
{
    public static IEndpointConventionBuilder MapHub<THub>(
        IEndpointRouteBuilder endpoints,
        string route,
        EventHostMetadata host,
        Action<HttpConnectionDispatcherOptions> configureConnections)
    {
        // ...
    }
}
```

## Parameters

- `endpoints` (`IEndpointRouteBuilder`)
  The application's endpoints.
- `route` (`string`)
  The route of the hub.
- `host` (`EventHostMetadata`)
  What the host sends. Only the endpoint clients connect to carries it, not the one they negotiate with first.
- `configureConnections` (`Action<HttpConnectionDispatcherOptions>`)
  Configures the connections of the hub.

## Returns

`IEndpointConventionBuilder` -- The endpoints of the hub.
