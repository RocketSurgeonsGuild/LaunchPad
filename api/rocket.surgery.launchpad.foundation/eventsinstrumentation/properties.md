# EventsInstrumentation Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventsInstrumentation](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventsinstrumentation.md)
- Kind: `Properties`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that sends it adds a span below that. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="activitysource"></a>

## ActivitySource

- Name: `ActivitySource`
- Modifiers: `static` `get`
- Returns: `ActivitySource`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Events/EventsInstrumentation.cs#L22)

The activity source.

```csharp
public static ActivitySource ActivitySource { get; }
```
