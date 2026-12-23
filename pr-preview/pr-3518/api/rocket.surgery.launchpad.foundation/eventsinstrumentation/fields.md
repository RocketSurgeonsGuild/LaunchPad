# EventsInstrumentation Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventsinstrumentation.md)
- Kind: `Fields`
- Members: `1`

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that sends it adds a span below that. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.a1e44b343780013c75eeb6c0b3d87ba2c43e22f2/src/Foundation/Events/EventsInstrumentation.cs)

The name of the activity source.

```csharp
public const static string Name
```
