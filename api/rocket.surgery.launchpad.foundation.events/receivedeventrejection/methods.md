# ReceivedEventRejection Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [ReceivedEventRejection](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/receivedeventrejection.md)
- Kind: `Methods`
- Members: `1`

Makes the [Reject](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

<a id="create"></a>
<a id="create-unprocessableentity"></a>

## Create(UnprocessableEntity)

- Name: `Create(UnprocessableEntity)`
- Returns: [Outcome](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/Foundation.Events/ReceivedEventRejection.cs#L18-L22)

Makes the result that carries the validation failures.

```csharp
public sealed class ReceivedEventRejection
{
    public Outcome Create(
        UnprocessableEntity problem)
    {
        // ...
    }
}
```

## Parameters

- `problem` (`UnprocessableEntity`)
  The failures, by property name.

## Returns

[Outcome](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome.md) -- The result.
