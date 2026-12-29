# EventsInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Methods`
- Members: `3`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that sends it adds a span below that. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="fail"></a>
<a id="fail-activity-exception"></a>

## Fail(Activity?, Exception)

- Name: `Fail(Activity?, Exception)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3569-merge.Sha.b7140f03c27c2412d81ba635c550cd72de749e93/src/Foundation.Events/EventsInstrumentation.cs#L65-L71)

Records on a span that what it describes failed.

```csharp
public static class EventsInstrumentation
{
    public static void Fail(
        Activity? activity,
        Exception exception)
    {
        // ...
    }
}
```

## Parameters

- `activity` (`Activity?`)
  The span, if there is one.
- `exception` (`Exception`)
  Why.

<a id="startsend"></a>
<a id="startsend-string-string-string-publishedevent-tevent"></a>

## StartSend(string, string, string, PublishedEvent<TEvent>)

- Name: `StartSend(string, string, string, PublishedEvent<TEvent>)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3569-merge.Sha.b7140f03c27c2412d81ba635c550cd72de749e93/src/Foundation.Events/EventsInstrumentation.cs#L38-L39)

Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running now, so an event that is sent later, or from a background service, stays in the trace of its publish.

```csharp
public static class EventsInstrumentation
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
- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.

<a id="startsend-string-string-outgoingevent"></a>

## StartSend(string, string, OutgoingEvent)

- Name: `StartSend(string, string, OutgoingEvent)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3569-merge.Sha.b7140f03c27c2412d81ba635c550cd72de749e93/src/Foundation.Events/EventsInstrumentation.cs#L53-L54)

Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was published in, however long ago that was, and not to the outbox that sends it.

```csharp
public static class EventsInstrumentation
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
- `outgoing` ([OutgoingEvent](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.
