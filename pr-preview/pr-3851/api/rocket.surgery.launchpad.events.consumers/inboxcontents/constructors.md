# InboxContents Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxContents](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)
- Kind: `Constructors`
- Members: `1`

What is in an inbox at one moment.

<a id="constructor"></a>
<a id="constructor-int-datetimeoffset"></a>

## InboxContents(int, DateTimeOffset?)

- Name: `Constructor(int, DateTimeOffset?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Consumers/InboxContents.cs#L9)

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
