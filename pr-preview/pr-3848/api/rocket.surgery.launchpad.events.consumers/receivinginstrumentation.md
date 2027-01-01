# ReceivingInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/ReceivingInstrumentation.cs)

The span of each delivery of an event to an application that handles it, and the count of deliveries by their outcome ( `launchpad.events.deliveries`) and of those an inbox skipped ( `launchpad.events.repeats`). They belong to the activity source and the meter of `Events.EventsInstrumentation`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class ReceivingInstrumentation
{
    // ...
}
```

## Methods

- [RecordDelivery(string, string, string, Outcome)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#recorddelivery-string-string-string-outcome) `static` -- Counts a delivery. A transport calls it once for each, when it knows the outcome.
- [RecordRepeat(string, string)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#recordrepeat-string-string) `static` -- Counts a delivery that an inbox skipped, as its event was handled before. The transport counts it as done too.
- [SetOutcome(Activity, Outcome)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#setoutcome-activity-outcome) `static` -- Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/done.md) marks the span as failed.
- [SetRepeated(Activity?)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#setrepeated-activity) `static` -- Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/done.md), doesn't tell it from an event that was handled now.
- [StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) : `Activity` `static` -- Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.
