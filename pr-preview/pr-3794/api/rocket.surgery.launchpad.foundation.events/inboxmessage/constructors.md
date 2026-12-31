# InboxMessage Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [InboxMessage](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events/inboxmessage.md)
- Kind: `Constructors`
- Members: `1`

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention).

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
