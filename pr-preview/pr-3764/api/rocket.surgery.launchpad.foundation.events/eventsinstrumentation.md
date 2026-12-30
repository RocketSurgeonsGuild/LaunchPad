# EventsInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1519`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/EventsInstrumentation.cs)

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that, and so does each delivery to an application that handles it. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventsInstrumentation
{
    // ...
}
```

## Properties

- [ActivitySource](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/properties.md#activitysource) : `ActivitySource` `static` `get` -- The activity source.

## Methods

- [Fail(Activity?, Exception)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#fail-activity-exception) `static` -- Records on a span that what it describes failed.
- [SetOutcome(Activity, Outcome)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#setoutcome-activity-outcome) `static` -- Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/done.md) marks the span as failed.
- [SetRepeated(Activity?)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#setrepeated-activity) `static` -- Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/done.md), doesn't tell it from an event that was handled now.
- [StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) : `Activity` `static` -- Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.
- [StartSend(string, string, string, PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#startsend-string-string-string-publishedevent-tevent) : `Activity?` `static` -- Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running now, so an event that is sent later, or from a background service, stays in the trace of its publish.
- [StartSend(string, string, OutgoingEvent)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#startsend-string-string-outgoingevent) : `Activity?` `static` -- Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was published in, however long ago that was, and not to the outbox that sends it.

## Fields

- [Name](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name) : `string` `static` -- The name of the activity source.
