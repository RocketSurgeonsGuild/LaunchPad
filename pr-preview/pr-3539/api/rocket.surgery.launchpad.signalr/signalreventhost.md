# SignalREventHost

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.signalr.md)
- Version: `2.0.1-pr.1438`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3539-merge.Sha.9aa858b4ff85d6c86ebbe6371a9adac3d47bd4b1/src/SignalR/SignalREventHost.cs)

Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.SignalR;

public static class SignalREventHost
{
    // ...
}
```

## Methods

- [AddHub(IServiceCollection)](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.signalr/signalreventhost/methods.md#addhub-iservicecollection) : `IServiceCollection` `static` -- Adds SignalR with the application's JSON contexts, and lets the clients of the hub speak JSON only, which is what an event is written as.
- [MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.signalr/signalreventhost/methods.md#maphub-iendpointroutebuilder-string-eventhostmetadata-action-httpconnectiondispatcheroptions) : `IEndpointConventionBuilder` `static` -- Maps the hub of an event host.
