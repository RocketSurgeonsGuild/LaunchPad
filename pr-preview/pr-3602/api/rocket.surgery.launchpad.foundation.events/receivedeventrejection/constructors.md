# ReceivedEventRejection Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3602/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [ReceivedEventRejection](/LaunchPad/pr-preview/pr-3602/api/rocket.surgery.launchpad.foundation.events/receivedeventrejection.md)
- Kind: `Constructors`
- Members: `1`

Makes the [Reject](/LaunchPad/pr-preview/pr-3602/api/rocket.surgery.launchpad.foundation.events/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

<a id="constructor"></a>

## ReceivedEventRejection

- Name: `Constructor`

```csharp
public sealed class ReceivedEventRejection
{
    public ReceivedEventRejection()
    {
        // ...
    }
}
```
