# Reject Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Reject](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.consumers/reject.md)
- Kind: `Constructors`
- Members: `1`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="constructor"></a>
<a id="constructor-string"></a>

## Reject(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Consumers/Outcome.cs#L36)

The event can never be handled. The message goes to the dead-letter queue at once.

```csharp
public record Reject
{
    public Reject(
        string Reason)
    {
        // ...
    }
}
```

## Parameters

- `Reason` (`string`)
  Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.consumers/rejectreasons.md).
