# InboxMessage Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [InboxMessage](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/inboxmessage.md)
- Kind: `Methods`
- Members: `1`

An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention).

<a id="create"></a>
<a id="create-string-string-string-string"></a>

## Create(string, string, string?, string)

- Name: `Create(string, string, string?, string)`
- Modifiers: `static`
- Returns: [InboxMessage](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/inboxmessage.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/Foundation.Events/InboxMessage.cs#L65-L77)

Makes the message of an event.

```csharp
public sealed class InboxMessage
{
    public static InboxMessage Create(
        string subscription,
        string eventName,
        string? source,
        string eventId)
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

## Returns

[InboxMessage](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/inboxmessage.md) -- The message, with the time of now.
