# InboxMessage Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxMessage](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxmessage.md)
- Kind: `Constructors`
- Members: `1`

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#retention).

<a id="constructor"></a>

## InboxMessage

- Name: `Constructor`

```csharp
public sealed class InboxMessage
{
    public InboxMessage()
    {
        // ...
    }
}
```
