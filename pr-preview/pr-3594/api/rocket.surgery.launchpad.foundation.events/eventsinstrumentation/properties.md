# EventsInstrumentation Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3594/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3594/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Properties`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that, and so does each delivery to an application that handles it. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3594/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="activitysource"></a>

## ActivitySource

- Name: `ActivitySource`
- Modifiers: `static` `get`
- Returns: `ActivitySource`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3594-merge.Sha.8622d6f7a82061d439208cbebc151a02ae079f95/src/Foundation.Events/EventsInstrumentation.cs#L22)

The activity source.

```csharp
public static ActivitySource ActivitySource { get; }
```
