# EventsInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1479`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.abae6e48570bd63837c968fdc03fd431a2ae6fff/src/Foundation.Events/EventsInstrumentation.cs)

The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that sends it adds a span below that. Nothing is recorded until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventsInstrumentation
{
    // ...
}
```

## Properties

- [ActivitySource](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/properties.md#activitysource) : `ActivitySource` `static` `get` -- The activity source.

## Methods

- [Fail(Activity?, Exception)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#fail-activity-exception) `static` -- Records on a span that what it describes failed.
- [StartSend(string, string, string, PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#startsend-string-string-string-publishedevent-tevent) : `Activity?` `static` -- Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running now, so an event that is sent later, or from a background service, stays in the trace of its publish.
- [StartSend(string, string, OutgoingEvent)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/methods.md#startsend-string-string-outgoingevent) : `Activity?` `static` -- Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was published in, however long ago that was, and not to the outbox that sends it.

## Fields

- [Name](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation/fields.md#name) : `string` `static` -- The name of the activity source.
