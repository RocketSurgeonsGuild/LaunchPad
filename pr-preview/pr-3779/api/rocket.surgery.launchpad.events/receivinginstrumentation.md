# ReceivingInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1707`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/Events/ReceivingInstrumentation.cs)

The span of each delivery of an event to an application that handles it. It belongs to the activity source of [EventsInstrumentation](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/eventsinstrumentation.md).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class ReceivingInstrumentation
{
    // ...
}
```

## Methods

- [SetOutcome(Activity, Outcome)](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/receivinginstrumentation/methods.md#setoutcome-activity-outcome) `static` -- Records on the span of a delivery what became of the event. Anything but [Done](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/done.md) marks the span as failed.
- [SetRepeated(Activity?)](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/receivinginstrumentation/methods.md#setrepeated-activity) `static` -- Records on the span of a delivery that the event was handled before, so an inbox skipped it ( `launchpad.event.repeated`). The answer, [Done](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/done.md), doesn't tell it from an event that was handled now.
- [StartProcess(string, string, string, string, IncomingEvent)](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events/receivinginstrumentation/methods.md#startprocess-string-string-string-string-incomingevent) : `Activity` `static` -- Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the handler while the span is current, so what the handler does is in that trace too.
