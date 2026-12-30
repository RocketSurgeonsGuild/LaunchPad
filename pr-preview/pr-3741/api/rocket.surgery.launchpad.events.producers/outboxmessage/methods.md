# OutboxMessage Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxMessage](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers/outboxmessage.md)
- Kind: `Methods`
- Members: `1`

An event in an outbox: it is saved with the application's changes, and deleted once the event is sent.

<a id="create"></a>
<a id="create-publishedevent-tevent-string-string-jsonserializeroptions"></a>

## Create(PublishedEvent<TEvent>, string, string, JsonSerializerOptions)

- Name: `Create(PublishedEvent<TEvent>, string, string, JsonSerializerOptions)`
- Modifiers: `static`
- Returns: [OutboxMessage](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers/outboxmessage.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/eventing/src/Events.Producers/OutboxMessage.cs#L94-L113)

Makes the message of a published event, with the event written as JSON. An `Events.IEventOutbox`1` calls it.

```csharp
public class OutboxMessage
{
    public static OutboxMessage Create<TEvent>(
        PublishedEvent<TEvent> published,
        string eventHost,
        string eventName,
        JsonSerializerOptions json)
    {
        // ...
    }
}
```

## Parameters

- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md))
  The event, with the ID, time and trace of its publish.
- `eventHost` (`string`)
  The full name of the event host that lists the event.
- `eventName` (`string`)
  The event's name on the wire.
- `json` (`JsonSerializerOptions`)
  The application's JSON options, which have to have a context that declares the event.

## Returns

[OutboxMessage](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) -- The message.

## Exceptions

- `NotSupportedException` -- No JSON context has metadata for the event.
