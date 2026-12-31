# OutboxRoute Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxRoute](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/outboxroute.md)
- Kind: `Constructors`
- Members: `1`

Which event of which event host a message is.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## OutboxRoute(string, string)

- Name: `Constructor(string, string)`

Which event of which event host a message is.

```csharp
public struct OutboxRoute
{
    public OutboxRoute(
        string EventHost,
        string EventName)
    {
        // ...
    }
}
```

## Parameters

- `EventHost` (`string`)
  The full name of the event host.
- `EventName` (`string`)
  The event's name on the wire.
