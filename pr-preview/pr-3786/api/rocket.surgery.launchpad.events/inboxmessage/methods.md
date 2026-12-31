# InboxMessage Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.events.md)
- Type: [InboxMessage](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.events/inboxmessage.md)
- Kind: `Methods`
- Members: `1`

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention).

<a id="create"></a>
<a id="create-string-string-string-string-datetimeoffset"></a>

## Create(string, string, string?, string, DateTimeOffset)

- Name: `Create(string, string, string?, string, DateTimeOffset)`
- Modifiers: `static`
- Returns: [InboxMessage](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.events/inboxmessage.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3786-merge.Sha.5d5fe808f0b1132ef067cefdf381cdebabfd5cc0/eventing/src/Events/InboxMessage.cs#L66-L78)

Makes the message of an event.

```csharp
public sealed class InboxMessage
{
    public static InboxMessage Create(
        string subscription,
        string eventName,
        string? source,
        string eventId,
        DateTimeOffset handledAt)
    {
        // ...
    }
}
```

## Parameters

- `subscription` (`string`)
  The subscription the event was received from.
- `eventName` (`string`)
  The event's name on the wire.
- `source` (`string?`)
  Which application published the event, or null when the message doesn't say.
- `eventId` (`string`)
  The ID of the event's publish.
- `handledAt` (`DateTimeOffset`)
  When its handler begins, which is now, by the application's `TimeProvider`.

## Returns

[InboxMessage](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.events/inboxmessage.md) -- The message.
