# SignalREventHost Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalREventHost](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost.md)
- Kind: `Methods`
- Members: `3`

Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.

<a id="addhub"></a>
<a id="addhub-iservicecollection"></a>

## AddHub(IServiceCollection)

- Name: `AddHub(IServiceCollection)`
- Modifiers: `static`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers.SignalR/SignalREventHost.cs#L36-L44)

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

<a id="addressbindings"></a>
<a id="addressbindings-iserviceprovider"></a>

## AddressBindings(IServiceProvider)

- Name: `AddressBindings(IServiceProvider)`
- Modifiers: `static`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers.SignalR/SignalREventHost.cs#L67-L71)

What the AsyncAPI documents say of the hub of an event host: the protocols its clients can speak. MessagePack is one only in an application that adds it, before or after its event hosts, so the application has to be asked.

```csharp
public static class SignalREventHost
{
    public static string AddressBindings(
        IServiceProvider services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  The application's services.

## Returns

`string` -- The JSON of the document's `bindings`.

<a id="maphub"></a>
<a id="maphub-iendpointroutebuilder-string-eventhostmetadata-action-httpconnectiondispatcheroptions"></a>

## MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)

- Name: `MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)`
- Modifiers: `static`
- Returns: `IEndpointConventionBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers.SignalR/SignalREventHost.cs#L93-L127)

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
  Configures the connections of the hub, after [SignalREventsOptions.CloseOnAuthenticationExpiration](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/properties.md#closeonauthenticationexpiration) did.

## Returns

`IEndpointConventionBuilder` -- The endpoints of the hub.
