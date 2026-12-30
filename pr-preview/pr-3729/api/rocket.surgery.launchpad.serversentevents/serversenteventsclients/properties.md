# ServerSentEventsClients Properties

- Package: [Rocket.Surgery.LaunchPad.ServerSentEvents](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.serversentevents.md)
- Type: [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md)
- Kind: `Properties`
- Members: `1`

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

<a id="count"></a>

## Count

- Name: `Count`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/eventing/src/ServerSentEvents/ServerSentEventsClients.cs#L63)

How many clients are connected.

```csharp
public int Count { get; }
```
