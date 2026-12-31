# ServerSentEventsOptions Properties

- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.serversentevents.md)
- Type: [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions.md)
- Kind: `Properties`
- Members: `2`

How the event hosts over server-sent events treat the clients connected to them.

<a id="clientbuffercapacity"></a>

## ClientBufferCapacity

- Name: `ClientBufferCapacity`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/ServerSentEvents/ServerSentEventsOptions.cs)

How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events without knowing it; it can connect again. It has to be at least 1.

```csharp
public int ClientBufferCapacity { get; set; }
```

<a id="keepaliveinterval"></a>

## KeepAliveInterval

- Name: `KeepAliveInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/ServerSentEvents/ServerSentEventsOptions.cs)

How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default; `Timeout.InfiniteTimeSpan` sends none.

```csharp
public TimeSpan KeepAliveInterval { get; set; }
```
