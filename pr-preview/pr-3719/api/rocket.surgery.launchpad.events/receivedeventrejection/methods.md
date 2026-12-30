# ReceivedEventRejection Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.md)
- Type: [ReceivedEventRejection](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/receivedeventrejection.md)
- Kind: `Methods`
- Members: `1`

Makes the [Reject](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

<a id="create"></a>
<a id="create-unprocessableentity"></a>

## Create(UnprocessableEntity)

- Name: `Create(UnprocessableEntity)`
- Returns: [Outcome](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/outcome.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events/ReceivedEventRejection.cs#L18-L22)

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

[Outcome](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/outcome.md) -- The result.
