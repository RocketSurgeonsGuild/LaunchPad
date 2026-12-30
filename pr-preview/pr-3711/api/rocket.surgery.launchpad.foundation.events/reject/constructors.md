# Reject Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Reject](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/reject.md)
- Kind: `Constructors`
- Members: `1`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="constructor"></a>
<a id="constructor-string"></a>

## Reject(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/eventing/src/Foundation.Events/Outcome.cs#L35)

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
  Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/rejectreasons.md).
