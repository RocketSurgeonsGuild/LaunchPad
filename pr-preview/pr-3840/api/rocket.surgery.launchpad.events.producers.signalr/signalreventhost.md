# SignalREventHost

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/eventing/src/Events.Producers.SignalR/SignalREventHost.cs)

Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

public static class SignalREventHost
{
    // ...
}
```

## Methods

- [AddHub(IServiceCollection)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost/methods.md#addhub-iservicecollection) : `IServiceCollection` `static` -- Adds SignalR with the application's JSON contexts, and lets the clients of the hub speak JSON, and MessagePack in an application that adds SignalR's MessagePack protocol: an event can be written as either.
- [AddressBindings(IServiceProvider)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost/methods.md#addressbindings-iserviceprovider) : `string` `static` -- What the AsyncAPI documents say of the hub of an event host: the protocols its clients can speak. MessagePack is one only in an application that adds it, before or after its event hosts, so the application has to be asked.
- [MapHub(IEndpointRouteBuilder, string, EventHostMetadata, Action<HttpConnectionDispatcherOptions>)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost/methods.md#maphub-iendpointroutebuilder-string-eventhostmetadata-action-httpconnectiondispatcheroptions) : `IEndpointConventionBuilder` `static` -- Maps the hub of an event host.
