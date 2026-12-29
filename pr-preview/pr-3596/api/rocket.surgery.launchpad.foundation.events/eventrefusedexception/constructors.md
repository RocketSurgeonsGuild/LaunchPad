# EventRefusedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventRefusedException](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.foundation.events/eventrefusedexception.md)
- Kind: `Constructors`
- Members: `1`

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.foundation.events/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

<a id="constructor"></a>
<a id="constructor-string-exception"></a>

## EventRefusedException(string, Exception?)

- Name: `Constructor(string, Exception?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3596-merge.Sha.3d245e4ccfc14d3b512eef2ce3139538349c85c2/src/Foundation.Events/EventRefusedException.cs#L10)

An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.foundation.events/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.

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
