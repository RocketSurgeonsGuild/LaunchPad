# EventsInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/api/rocket.surgery.launchpad.events.md)
- Type: [EventsInstrumentation](/LaunchPad/api/rocket.surgery.launchpad.events/eventsinstrumentation.md)
- Kind: `Methods`
- Members: `2`

The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded or measured until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="createmeter"></a>

## CreateMeter

- Name: `CreateMeter`
- Modifiers: `static`
- Returns: `Meter`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/eventing/src/Events/EventsInstrumentation.cs#L51)

Makes a meter for what is measured when somebody asks, such as the events that wait in an outbox. It belongs to one application of the process, whose services dispose it.

```csharp
public static class EventsInstrumentation
{
    public static Meter CreateMeter()
    {
        // ...
    }
}
```

## Returns

`Meter` -- The meter.

<a id="fail"></a>
<a id="fail-activity-exception"></a>

## Fail(Activity?, Exception)

- Name: `Fail(Activity?, Exception)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/eventing/src/Events/EventsInstrumentation.cs#L61-L67)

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
