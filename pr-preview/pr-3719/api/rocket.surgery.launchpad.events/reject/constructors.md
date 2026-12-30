# Reject Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.md)
- Type: [Reject](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/reject.md)
- Kind: `Constructors`
- Members: `1`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="constructor"></a>
<a id="constructor-string"></a>

## Reject(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events/Outcome.cs#L35)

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
  Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/rejectreasons.md).
