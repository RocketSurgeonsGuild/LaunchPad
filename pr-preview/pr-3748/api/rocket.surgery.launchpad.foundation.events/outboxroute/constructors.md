# OutboxRoute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxRoute](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events/outboxroute.md)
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
