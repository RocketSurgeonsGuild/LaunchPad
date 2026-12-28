# OutboxMessage Constructors

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [OutboxMessage](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage.md)
- Kind: `Constructors`
- Members: `1`

An event in the outbox: a row that is saved with the application's changes, and deleted once the event is sent.

<a id="constructor"></a>

## OutboxMessage

- Name: `Constructor`

```csharp
public sealed class OutboxMessage
{
    public OutboxMessage()
    {
        // ...
    }
}
```
