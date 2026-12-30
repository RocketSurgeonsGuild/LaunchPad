# ReceivingInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1683`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/ReceivingInstrumentation.cs)

The span of each delivery of an event to an application that handles it. It belongs to the activity source of [EventsInstrumentation](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventsinstrumentation.md).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class ReceivingInstrumentation
{
    // ...
}
```

## Methods

- [SetOutcome(Activity, Outcome)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/receivinginstrumentation/methods.md#setoutcome-activity-outcome) `static` -- Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/done.md) marks the span as failed.
- [SetRepeated(Activity?)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/receivinginstrumentation/methods.md#setrepeated-activity) `static` -- Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/done.md), doesn't tell it from an event that was handled now.
- [StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/receivinginstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) : `Activity` `static` -- Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.
