# SignalREventHost

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3607/api/rocket.surgery.launchpad.signalr.md)
- Version: `2.0.1-pr.1487`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3607-merge.Sha.89cb59646074a6c4fe1c008b9a88e167539c284b/src/SignalR/SignalREventHost.cs)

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

- [AddHub(IServiceCollection)](/LaunchPad/pr-preview/pr-3607/api/rocket.surgery.launchpad.signalr/signalreventhost/methods.md#addhub-iservicecollection) : `IServiceCollection` `static` -- Adds SignalR with the application's JSON contexts, and lets the clients of the hub speak JSON, and MessagePack in an application that adds SignalR's MessagePack protocol: an event can be written as either.
- [AddressBindings(IServiceProvider)](/LaunchPad/pr-preview/pr-3607/api/rocket.surgery.launchpad.signalr/signalreventhost/methods.md#addressbindings-iserviceprovider) : `string` `static` -- What the AsyncAPI documents say of the hub of an event host: the protocols its clients can speak. MessagePack is one only in an application that adds it, before or after its event hosts, so the application has to be asked.
- [MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)](/LaunchPad/pr-preview/pr-3607/api/rocket.surgery.launchpad.signalr/signalreventhost/methods.md#maphub-iendpointroutebuilder-string-eventhostmetadata-action-httpconnectiondispatcheroptions) : `IEndpointConventionBuilder` `static` -- Maps the hub of an event host.
