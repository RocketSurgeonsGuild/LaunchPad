# SignalREventsOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalREventsOptions](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions.md)
- Kind: `Properties`
- Members: `3`

How the event hosts over SignalR treat the clients connected to them. An application's own hubs are left alone.

<a id="closeonauthenticationexpiration"></a>

## CloseOnAuthenticationExpiration

- Name: `CloseOnAuthenticationExpiration`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Producers.SignalR/SignalREventsOptions.cs)

Whether a client is disconnected when its token or sign-in expires, as it is by default. It can connect again with a new one. This is `HttpConnectionDispatcherOptions.CloseOnAuthenticationExpiration` of every event host, and one that sets that in its `ConfigureConnections` decides for itself. A host that allows anonymous clients doesn't disconnect any unless it says so there.

```csharp
public bool CloseOnAuthenticationExpiration { get; set; }
```

<a id="maxconnections"></a>

## MaxConnections

- Name: `MaxConnections`
- Modifiers: `nullable` `get; set`
- Returns: `int?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Producers.SignalR/SignalREventsOptions.cs)

How many connections all clients together can have to the event hosts of this instance over SignalR, 10,000 by default, or null for any number. One more is answered with 503. It has to be at least 1.

```csharp
public int? MaxConnections { get; set; }
```

<a id="maxconnectionsperuser"></a>

## MaxConnectionsPerUser

- Name: `MaxConnectionsPerUser`
- Modifiers: `nullable` `get; set`
- Returns: `int?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Producers.SignalR/SignalREventsOptions.cs)

How many connections one user can have to the event hosts of this instance over SignalR, 100 by default, or null for any number. One more is answered with 429. Connections without a user ID count only for [SignalREventsOptions.MaxConnections](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions/properties.md#maxconnections). It has to be at least 1.

```csharp
public int? MaxConnectionsPerUser { get; set; }
```
