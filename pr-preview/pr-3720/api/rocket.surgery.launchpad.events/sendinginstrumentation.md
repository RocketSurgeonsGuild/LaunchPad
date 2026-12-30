# SendingInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1726`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events/SendingInstrumentation.cs)

The spans of publishing an event and of each event host that sends it. They belong to the activity source of [EventsInstrumentation](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/eventsinstrumentation.md).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class SendingInstrumentation
{
    // ...
}
```

## Methods

- [StartSend(string, string, string, PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/sendinginstrumentation/methods.md#startsend-string-string-string-publishedevent-tevent) : `Activity?` `static` -- Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running now, so an event that is sent later, or from a background service, stays in the trace of its publish.
- [StartSend(string, string, OutgoingEvent)](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events/sendinginstrumentation/methods.md#startsend-string-string-outgoingevent) : `Activity?` `static` -- Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was published in, however long ago that was, and not to the outbox that sends it.
