# EventsInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1582`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.f587cb88c9d0a51d2188ec5125989538f0578830/eventing/src/Events/EventsInstrumentation.cs)

The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded or measured until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventsInstrumentation
{
    // ...
}
```

## Properties

- [ActivitySource](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/properties.md#activitysource) : `ActivitySource` `static` `get` -- The activity source.
- [Meter](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/properties.md#meter) : `Meter` `static` `get` -- The meter of what is counted when it happens, such as the deliveries of events.

## Methods

- [CreateMeter](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/methods.md#createmeter) : `Meter` `static` -- Makes a meter for what is measured when somebody asks, such as the events that wait in an outbox. It belongs to one application of the process, whose services dispose it.
- [Fail(Activity?, Exception)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/methods.md#fail-activity-exception) `static` -- Records on a span that what it describes failed.

## Fields

- [EventHostTag](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#eventhosttag) : `string` `static` -- The name of the tag that says which event host a measurement is about: its full name.
- [EventNameTag](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#eventnametag) : `string` `static` -- The name of the tag that says which event a measurement is about: its name on the wire.
- [Name](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name) : `string` `static` -- The name of the activity source and of the meters.
