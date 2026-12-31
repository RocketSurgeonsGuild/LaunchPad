# EventsInstrumentation Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events/eventsinstrumentation.md)
- Kind: `Properties`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="activitysource"></a>

## ActivitySource

- Name: `ActivitySource`
- Modifiers: `static` `get`
- Returns: `ActivitySource`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/eventing/src/Events/EventsInstrumentation.cs#L23)

The activity source.

```csharp
public static ActivitySource ActivitySource { get; }
```
