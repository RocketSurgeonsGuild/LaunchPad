# EventsInstrumentation Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md)
- Kind: `Fields`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that sends it adds a span below that. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/Foundation.Events/EventsInstrumentation.cs)

The name of the activity source.

```csharp
public const static string Name
```
