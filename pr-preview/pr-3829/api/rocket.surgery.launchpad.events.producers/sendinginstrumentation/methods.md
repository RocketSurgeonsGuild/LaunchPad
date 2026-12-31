# SendingInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.md)
- Type: [SendingInstrumentation](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers/sendinginstrumentation.md)
- Kind: `Methods`
- Members: `2`

The spans of publishing an event and of each event host that sends it, and the count of the events a broker refused ( `launchpad.events.refusals`). They belong to the activity source and the meter of `Events.EventsInstrumentation`.

<a id="startsend"></a>
<a id="startsend-string-string-string-publishedevent-tevent"></a>

## StartSend(string, string, string, PublishedEvent<TEvent>)

- Name: `StartSend(string, string, string, PublishedEvent<TEvent>)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/eventing/src/Events.Producers/SendingInstrumentation.cs#L38-L39)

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
- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.

<a id="startsend-string-string-outgoingevent"></a>

## StartSend(string, string, OutgoingEvent)

- Name: `StartSend(string, string, OutgoingEvent)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/eventing/src/Events.Producers/SendingInstrumentation.cs#L52-L53)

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
- `outgoing` ([OutgoingEvent](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers/outgoingevent.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.
