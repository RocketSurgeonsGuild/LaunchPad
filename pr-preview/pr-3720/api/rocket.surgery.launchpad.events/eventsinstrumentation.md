# EventsInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1726`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events/EventsInstrumentation.cs)

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventsInstrumentation
{
    // ...
}
```

## Properties

- [ActivitySource](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/eventsinstrumentation/properties.md#activitysource) : `ActivitySource` `static` `get` -- The activity source.

## Methods

- [Fail(Activity?, Exception)](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/eventsinstrumentation/methods.md#fail-activity-exception) `static` -- Records on a span that what it describes failed.

## Fields

- [Name](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name) : `string` `static` -- The name of the activity source.
