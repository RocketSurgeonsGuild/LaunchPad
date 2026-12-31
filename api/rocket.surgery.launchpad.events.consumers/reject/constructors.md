# Reject Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md)
- Kind: `Constructors`
- Members: `1`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="constructor"></a>
<a id="constructor-string"></a>

## Reject(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.195d34d994e3beef3a1e214a8d2b22e2baac1259/eventing/src/Events.Consumers/Outcome.cs#L36)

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
  Why, in a few words. It is kept with the message; LaunchPad's own reasons are [RejectReasons](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons.md).
