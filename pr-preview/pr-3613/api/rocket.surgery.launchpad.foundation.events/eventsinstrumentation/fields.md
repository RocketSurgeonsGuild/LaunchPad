# EventsInstrumentation Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Fields`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that, and so does each delivery to an application that handles it. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3613-merge.Sha.8e999efd5d3dc93e276ef0c00ab440f5e44aaa3c/src/Foundation.Events/EventsInstrumentation.cs)

The name of the activity source.

```csharp
public const static string Name
```
