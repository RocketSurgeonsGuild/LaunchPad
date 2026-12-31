# SignalREventsOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Producers.SignalR/SignalREventsOptions.cs)

How the event hosts over SignalR treat the clients connected to them. An application's own hubs are left alone.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

public sealed class SignalREventsOptions
{
    // ...
}
```

## Constructors

- [SignalREventsOptions](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/constructors.md#constructor)

## Properties

- [CloseOnAuthenticationExpiration](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/properties.md#closeonauthenticationexpiration) : `bool` `get; set` -- Whether a client is disconnected when its token or sign-in expires, as it is by default. It can connect again with a new one. This is `HttpConnectionDispatcherOptions.CloseOnAuthenticationExpiration` of every event host, and one that sets that in its `ConfigureConnections` decides for itself. A host that allows anonymous clients doesn't disconnect any unless it says so there.
- [MaxConnections](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/properties.md#maxconnections) : `int?` `get; set` -- How many connections all clients together can have to the event hosts of this instance over SignalR, 10,000 by default, or null for any number. One more is answered with 503. It has to be at least 1.
- [MaxConnectionsPerUser](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/properties.md#maxconnectionsperuser) : `int?` `get; set` -- How many connections one user can have to the event hosts of this instance over SignalR, 100 by default, or null for any number. One more is answered with 429. Connections without a user ID count only for [SignalREventsOptions.MaxConnections](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/properties.md#maxconnections). It has to be at least 1.
