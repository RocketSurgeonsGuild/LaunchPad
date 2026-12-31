# ReceivingInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.f310ffcdba6310a330cd32ab064d8e711b2ecdd5/eventing/src/Events.Consumers/ReceivingInstrumentation.cs)

The span of each delivery of an event to an application that handles it, and the count of deliveries by their outcome ( `launchpad.events.deliveries`). They belong to the activity source and the meter of `Events.EventsInstrumentation`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class ReceivingInstrumentation
{
    // ...
}
```

## Methods

- [RecordDelivery(string, string, string, Outcome)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#recorddelivery-string-string-string-outcome) `static` -- Counts a delivery. A transport calls it once for each, when it knows the outcome.
- [SetOutcome(Activity, Outcome)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#setoutcome-activity-outcome) `static` -- Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/done.md) marks the span as failed.
- [SetRepeated(Activity?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#setrepeated-activity) `static` -- Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/done.md), doesn't tell it from an event that was handled now.
- [StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) : `Activity` `static` -- Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.
