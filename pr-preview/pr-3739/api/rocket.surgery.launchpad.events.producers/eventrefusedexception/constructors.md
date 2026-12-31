# EventRefusedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.producers.md)
- Type: [EventRefusedException](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.producers/eventrefusedexception.md)
- Kind: `Constructors`
- Members: `1`

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

<a id="constructor"></a>
<a id="constructor-string-exception"></a>

## EventRefusedException(string, Exception?)

- Name: `Constructor(string, Exception?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/eventing/src/Events.Producers/EventRefusedException.cs#L10)

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

```csharp
public sealed class EventRefusedException
{
    public EventRefusedException(
        string message,
        Exception? innerException = null)
    {
        // ...
    }
}
```

## Parameters

- `message` (`string`)
  Why the event can't be sent.
- `innerException` (`Exception?`) `optional`
  What the broker's client reported.
