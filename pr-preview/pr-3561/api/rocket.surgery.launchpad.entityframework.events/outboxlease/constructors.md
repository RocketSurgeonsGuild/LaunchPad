# OutboxLease Constructors

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [OutboxLease](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.entityframework.events/outboxlease.md)
- Kind: `Constructors`
- Members: `1`

The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.

<a id="constructor"></a>

## OutboxLease

- Name: `Constructor`

```csharp
public sealed class OutboxLease
{
    public OutboxLease()
    {
        // ...
    }
}
```
