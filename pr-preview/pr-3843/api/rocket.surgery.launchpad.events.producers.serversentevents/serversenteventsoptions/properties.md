# ServerSentEventsOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions.md)
- Kind: `Properties`
- Members: `5`

How the event hosts over server-sent events treat the clients connected to them.

<a id="clientbuffercapacity"></a>

## ClientBufferCapacity

- Name: `ClientBufferCapacity`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events without knowing it; it can connect again. It has to be at least 1.

```csharp
public int ClientBufferCapacity { get; set; }
```

<a id="closeonauthenticationexpiration"></a>

## CloseOnAuthenticationExpiration

- Name: `CloseOnAuthenticationExpiration`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

Whether a client's stream ends when its token or sign-in expires, as it does by default. It can connect again with a new one. A host that allows anonymous clients ends none.

```csharp
public bool CloseOnAuthenticationExpiration { get; set; }
```

<a id="keepaliveinterval"></a>

## KeepAliveInterval

- Name: `KeepAliveInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default; `Timeout.InfiniteTimeSpan` sends none.

```csharp
public TimeSpan KeepAliveInterval { get; set; }
```

<a id="maxconnections"></a>

## MaxConnections

- Name: `MaxConnections`
- Modifiers: `nullable` `get; set`
- Returns: `int?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

How many streams all clients together can have from the event hosts of this instance over server-sent events, 10,000 by default, or null for any number. One more is answered with 503. It has to be at least 1.

```csharp
public int? MaxConnections { get; set; }
```

<a id="maxconnectionsperuser"></a>

## MaxConnectionsPerUser

- Name: `MaxConnectionsPerUser`
- Modifiers: `nullable` `get; set`
- Returns: `int?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsOptions.cs)

How many streams one user can have from the event hosts of this instance over server-sent events, 100 by default, or null for any number. One more is answered with 429. Streams without a user ID count only for [ServerSentEventsOptions.MaxConnections](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions/properties.md#maxconnections). It has to be at least 1.

```csharp
public int? MaxConnectionsPerUser { get; set; }
```
