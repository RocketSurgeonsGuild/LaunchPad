# ReceivingInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [ReceivingInstrumentation](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation.md)
- Kind: `Methods`
- Members: `5`

The span of each delivery of an event to an application that handles it, and the count of deliveries by their outcome ( `launchpad.events.deliveries`) and of those an inbox skipped ( `launchpad.events.repeats`). They belong to the activity source and the meter of `Events.EventsInstrumentation`.

<a id="recorddelivery"></a>
<a id="recorddelivery-string-string-string-outcome"></a>

## RecordDelivery(string, string, string, Outcome)

- Name: `RecordDelivery(string, string, string, Outcome)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/ReceivingInstrumentation.cs#L40-L48)

Counts a delivery. A transport calls it once for each, when it knows the outcome.

```csharp
public static class ReceivingInstrumentation
{
    public static void RecordDelivery(
        string eventHost,
        string eventName,
        string subscription,
        Outcome outcome)
    {
        // ...
    }
}
```

## Parameters

- `eventHost` (`string`)
  The full name of the event host that receives the event.
- `eventName` (`string`)
  The name on the wire of the event the subscription is for.
- `subscription` (`string`)
  What it was received from.
- `outcome` ([Outcome](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/outcome.md))
  What the handler answered.

<a id="recordrepeat"></a>
<a id="recordrepeat-string-string"></a>

## RecordRepeat(string, string)

- Name: `RecordRepeat(string, string)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/ReceivingInstrumentation.cs#L130)

Counts a delivery that an inbox skipped, as its event was handled before. The transport counts it as done too.

```csharp
public static class ReceivingInstrumentation
{
    public static void RecordRepeat(
        string eventName,
        string subscription)
    {
        // ...
    }
}
```

## Parameters

- `eventName` (`string`)
  The name on the wire of the event the subscription is for.
- `subscription` (`string`)
  What it was received from.

<a id="setoutcome"></a>
<a id="setoutcome-activity-outcome"></a>

## SetOutcome(Activity, Outcome)

- Name: `SetOutcome(Activity, Outcome)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/ReceivingInstrumentation.cs#L108-L114)

Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/done.md) marks the span as failed.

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
  The span [ReceivingInstrumentation.StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) started.
- `outcome` ([Outcome](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/outcome.md))
  What the handler answered.

<a id="setrepeated"></a>
<a id="setrepeated-activity"></a>

## SetRepeated(Activity?)

- Name: `SetRepeated(Activity?)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/ReceivingInstrumentation.cs#L139-L145)

Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/done.md), doesn't tell it from an event that was handled now.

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/ReceivingInstrumentation.cs#L67-L98)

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
- `incoming` ([IncomingEvent](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/incomingevent.md))
  The delivery.

## Returns

`Activity` -- The span, which the caller disposes.

## Remarks

A span the broker's own client has started already is the parent when it is in the event's trace, and linked when it isn't. An event that carries no usable trace starts a new one. When nothing listens there is still an activity, which records nothing but carries the trace on to the requests the handler sends and the events it publishes.
