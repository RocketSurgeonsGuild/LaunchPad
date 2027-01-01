# EventsInstrumentation Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events/eventsinstrumentation.md)
- Kind: `Properties`
- Members: `2`

The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded or measured until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="activitysource"></a>

## ActivitySource

- Name: `ActivitySource`
- Modifiers: `static` `get`
- Returns: `ActivitySource`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events/EventsInstrumentation.cs#L24)

The activity source.

```csharp
public static ActivitySource ActivitySource { get; }
```

<a id="meter"></a>

## Meter

- Name: `Meter`
- Modifiers: `static` `get`
- Returns: `Meter`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events/EventsInstrumentation.cs#L29)

The meter of what is counted when it happens, such as the deliveries of events.

```csharp
public static Meter Meter { get; }
```
