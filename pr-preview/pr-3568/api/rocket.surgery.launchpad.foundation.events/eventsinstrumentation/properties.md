# EventsInstrumentation Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Properties`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that sends it adds a span below that. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="activitysource"></a>

## ActivitySource

- Name: `ActivitySource`
- Modifiers: `static` `get`
- Returns: `ActivitySource`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3568-merge.Sha.3a084ee87f10be02d49dfee7fc849867414f6180/src/Foundation.Events/EventsInstrumentation.cs#L22)

The activity source.

```csharp
public static ActivitySource ActivitySource { get; }
```
