# InboxContents Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxContents](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)
- Kind: `Constructors`
- Members: `1`

What is in an inbox at one moment.

<a id="constructor"></a>
<a id="constructor-int-datetimeoffset"></a>

## InboxContents(int, DateTimeOffset?)

- Name: `Constructor(int, DateTimeOffset?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/eventing/src/Events.Consumers/InboxContents.cs#L9)

What is in an inbox at one moment.

```csharp
public record InboxContents
{
    public InboxContents(
        int Remembered,
        DateTimeOffset? Oldest)
    {
        // ...
    }
}
```

## Parameters

- `Remembered` (`int`)
  How many events are remembered as handled.
- `Oldest` (`DateTimeOffset?`)
  When the one was handled that is remembered the longest, in UTC, or null when there is none.
