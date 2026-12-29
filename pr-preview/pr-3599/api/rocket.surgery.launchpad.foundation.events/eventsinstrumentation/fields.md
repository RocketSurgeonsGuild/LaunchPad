# EventsInstrumentation Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Fields`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that, and so does each delivery to an application that handles it. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3599-merge.Sha.d8f993159206a21e5d13c3e09cb36bda1ee0455b/src/Foundation.Events/EventsInstrumentation.cs)

The name of the activity source.

```csharp
public const static string Name
```
