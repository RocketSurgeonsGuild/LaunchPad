# ReceivingInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [ReceivingInstrumentation](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/receivinginstrumentation.md)
- Kind: `Methods`
- Members: `3`

The span of each delivery of an event to an application that handles it. It belongs to the activity source of [EventsInstrumentation](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md).

<a id="setoutcome"></a>
<a id="setoutcome-activity-outcome"></a>

## SetOutcome(Activity, Outcome)

- Name: `SetOutcome(Activity, Outcome)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/ReceivingInstrumentation.cs#L72-L84)

Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/done.md) marks the span as failed.

```csharp
public static class ReceivingInstrumentation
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
  The span [ReceivingInstrumentation.StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/receivinginstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) started.
- `outcome` ([Outcome](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/outcome.md))
  What the handler answered.

<a id="setrepeated"></a>
<a id="setrepeated-activity"></a>

## SetRepeated(Activity?)

- Name: `SetRepeated(Activity?)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/ReceivingInstrumentation.cs#L93-L99)

Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/done.md), doesn't tell it from an event that was handled now.

```csharp
public static class ReceivingInstrumentation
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/ReceivingInstrumentation.cs#L31-L62)

Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.

```csharp
public static class ReceivingInstrumentation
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
- `incoming` ([IncomingEvent](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))
  The delivery.

## Returns

`Activity` -- The span, which the caller disposes.

## Remarks

A span the broker's own client has started already is the parent when it is in the event's trace, and linked when it isn't. An event that carries no usable trace starts a new one. When nothing listens there is still an activity, which records nothing but carries the trace on to the requests the handler sends and the events it publishes.
