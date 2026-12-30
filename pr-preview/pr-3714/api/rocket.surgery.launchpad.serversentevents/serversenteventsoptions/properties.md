# ServerSentEventsOptions Properties

- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents.md)
- Type: [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions.md)
- Kind: `Properties`
- Members: `2`

How the event hosts over server-sent events treat the clients connected to them.

<a id="clientbuffercapacity"></a>

## ClientBufferCapacity

- Name: `ClientBufferCapacity`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/ServerSentEvents/ServerSentEventsOptions.cs)

How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events without knowing it; it can connect again. It has to be at least 1.

```csharp
public int ClientBufferCapacity { get; set; }
```

<a id="keepaliveinterval"></a>

## KeepAliveInterval

- Name: `KeepAliveInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2fa5677dda01dfffa3f19989d8a4e3751a6ecfdb/eventing/src/ServerSentEvents/ServerSentEventsOptions.cs)

How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default; `Timeout.InfiniteTimeSpan` sends none.

```csharp
public TimeSpan KeepAliveInterval { get; set; }
```
