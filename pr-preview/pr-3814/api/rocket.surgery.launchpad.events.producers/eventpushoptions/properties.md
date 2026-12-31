# EventPushOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventPushOptions](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers/eventpushoptions.md)
- Kind: `Properties`
- Members: `2`

How the events of committed changes are pushed to connected clients, which happens in the background.

<a id="queuesize"></a>

## QueueSize

- Name: `QueueSize`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3814-merge.Sha.390d318c365bebc7cf08bbc729f77adf6bb117a4/eventing/src/Events.Producers/EventPushOptions.cs)

How many events can wait to be pushed by one event host, 1000 by default. An event that finds the queue full is not pushed, and logged as a warning. A commit hands over all of its events at once, so make this larger than the most events one commit has.

```csharp
public int QueueSize { get; set; }
```

<a id="stoptimeout"></a>

## StopTimeout

- Name: `StopTimeout`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3814-merge.Sha.390d318c365bebc7cf08bbc729f77adf6bb117a4/eventing/src/Events.Producers/EventPushOptions.cs)

How long an application that stops waits for the events that are still to be pushed, five seconds by default. It is part of the host's own `ShutdownTimeout`.

```csharp
public TimeSpan StopTimeout { get; set; }
```
