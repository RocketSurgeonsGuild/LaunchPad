# SendingInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.md)
- Type: [SendingInstrumentation](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/sendinginstrumentation.md)
- Kind: `Methods`
- Members: `2`

The spans of publishing an event and of each event host that sends it. They belong to the activity source of [EventsInstrumentation](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/eventsinstrumentation.md).

<a id="startsend"></a>
<a id="startsend-string-string-string-publishedevent-tevent"></a>

## StartSend(string, string, string, PublishedEvent<TEvent>)

- Name: `StartSend(string, string, string, PublishedEvent<TEvent>)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/SendingInstrumentation.cs#L27-L28)

Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running now, so an event that is sent later, or from a background service, stays in the trace of its publish.

```csharp
public static class SendingInstrumentation
{
    public static Activity? StartSend<TEvent>(
        string system,
        string destination,
        string eventName,
        PublishedEvent<TEvent> published)
    {
        // ...
    }
}
```

## Parameters

- `system` (`string`)
  The transport, as `messaging.system`.
- `destination` (`string`)
  What the event is sent to, as `messaging.destination.name`.
- `eventName` (`string`)
  The event's name on the wire.
- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/publishedevent-1.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.

<a id="startsend-string-string-outgoingevent"></a>

## StartSend(string, string, OutgoingEvent)

- Name: `StartSend(string, string, OutgoingEvent)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/SendingInstrumentation.cs#L41-L42)

Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was published in, however long ago that was, and not to the outbox that sends it.

```csharp
public static class SendingInstrumentation
{
    public static Activity? StartSend(
        string system,
        string destination,
        OutgoingEvent outgoing)
    {
        // ...
    }
}
```

## Parameters

- `system` (`string`)
  The transport, as `messaging.system`.
- `destination` (`string`)
  What the event is sent to, as `messaging.destination.name`.
- `outgoing` ([OutgoingEvent](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/outgoingevent.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.
