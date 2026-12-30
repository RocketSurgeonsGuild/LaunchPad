# EventsInstrumentation Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Methods`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="fail"></a>
<a id="fail-activity-exception"></a>

## Fail(Activity?, Exception)

- Name: `Fail(Activity?, Exception)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/EventsInstrumentation.cs#L33-L39)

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
