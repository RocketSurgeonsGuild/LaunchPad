# InboxContents Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxContents](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)
- Kind: `Constructors`
- Members: `1`

What is in an inbox at one moment.

<a id="constructor"></a>
<a id="constructor-int-datetime"></a>

## InboxContents(int, DateTime?)

- Name: `Constructor(int, DateTime?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Consumers/InboxContents.cs#L9)

What is in an inbox at one moment.

```csharp
public record InboxContents
{
    public InboxContents(
        int Remembered,
        DateTime? Oldest)
    {
        // ...
    }
}
```

## Parameters

- `Remembered` (`int`)
  How many events are remembered as handled.
- `Oldest` (`DateTime?`)
  When the one was handled that is remembered the longest, in UTC, or null when there is none.
