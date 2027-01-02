# ReceivedEventRejection Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [ReceivedEventRejection](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/receivedeventrejection.md)
- Kind: `Methods`
- Members: `1`

Makes the [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

<a id="create"></a>
<a id="create-unprocessableentity"></a>

## Create(UnprocessableEntity)

- Name: `Create(UnprocessableEntity)`
- Returns: [Outcome](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/outcome.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/eventing/src/Events.Consumers/ReceivedEventRejection.cs#L18-L22)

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
  The failures, by the path of the member each is about.

## Returns

[Outcome](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/outcome.md) -- The result.
