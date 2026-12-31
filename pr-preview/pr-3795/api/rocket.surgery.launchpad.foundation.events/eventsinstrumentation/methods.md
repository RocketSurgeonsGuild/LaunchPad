# EventsInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Methods`
- Members: `6`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that, and so does each delivery to an application that handles it. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="fail"></a>
<a id="fail-activity-exception"></a>

## Fail(Activity?, Exception)

- Name: `Fail(Activity?, Exception)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventsInstrumentation.cs#L155-L161)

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

<a id="setoutcome"></a>
<a id="setoutcome-activity-outcome"></a>

## SetOutcome(Activity, Outcome)

- Name: `SetOutcome(Activity, Outcome)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventsInstrumentation.cs#L117-L129)

Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/done.md) marks the span as failed.

```csharp
public static class EventsInstrumentation
{
    public static void SetOutcome(
        Activity activity,
        Outcome outcome)
    {
        // ...
    }
}
```

## Parameters

- `activity` (`Activity`)
  The span [EventsInstrumentation.StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) started.
- `outcome` ([Outcome](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outcome.md))
  What the handler answered.

<a id="setrepeated"></a>
<a id="setrepeated-activity"></a>

## SetRepeated(Activity?)

- Name: `SetRepeated(Activity?)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventsInstrumentation.cs#L139-L145)

Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/done.md), doesn't tell it from an event that was handled now.

```csharp
public static class EventsInstrumentation
{
    public static void SetRepeated(
        Activity? activity)
    {
        // ...
    }
}
```

## Parameters

- `activity` (`Activity?`)
  The span that is current, which is the delivery's or one below it.

<a id="startprocess"></a>
<a id="startprocess-string-string-string-string-incomingevent"></a>

## StartProcess(string, string, string, string, IncomingEvent)

- Name: `StartProcess(string, string, string, string, IncomingEvent)`
- Modifiers: `static`
- Returns: `Activity`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventsInstrumentation.cs#L75-L106)

Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.

```csharp
public static class EventsInstrumentation
{
    public static Activity StartProcess(
        string system,
        string destination,
        string subscription,
        string eventName,
        IncomingEvent incoming)
    {
        // ...
    }
}
```

## Parameters

- `system` (`string`)
  The transport, as `messaging.system`.
- `destination` (`string`)
  What the event was sent to, as `messaging.destination.name`.
- `subscription` (`string`)
  What it was received from, as `messaging.destination.subscription.name`.
- `eventName` (`string`)
  The name on the wire of the event the subscription is for.
- `incoming` ([IncomingEvent](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))
  The delivery.

## Returns

`Activity` -- The span, which the caller disposes.

## Remarks

A span the broker's own client has started already is the parent when it is in the event's trace, and linked when it isn't. An event that carries no usable trace starts a new one. When nothing listens there is still an activity, which records nothing but carries the trace on to the requests the handler sends and the events it publishes.

<a id="startsend"></a>
<a id="startsend-string-string-string-publishedevent-tevent"></a>

## StartSend(string, string, string, PublishedEvent<TEvent>)

- Name: `StartSend(string, string, string, PublishedEvent<TEvent>)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventsInstrumentation.cs#L38-L39)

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
- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.

<a id="startsend-string-string-outgoingevent"></a>

## StartSend(string, string, OutgoingEvent)

- Name: `StartSend(string, string, OutgoingEvent)`
- Modifiers: `static` `nullable`
- Returns: `Activity?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/EventsInstrumentation.cs#L53-L54)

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
- `outgoing` ([OutgoingEvent](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))
  The event.

## Returns

`Activity?` -- The span, or null when nothing listens or the trace isn't sampled.
