# ServerSentEventsClients Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients.md)
- Kind: `Properties`
- Members: `1`

The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.

<a id="count"></a>

## Count

- Name: `Count`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsClients.cs#L67)

How many clients are connected.

```csharp
public int Count { get; }
```
