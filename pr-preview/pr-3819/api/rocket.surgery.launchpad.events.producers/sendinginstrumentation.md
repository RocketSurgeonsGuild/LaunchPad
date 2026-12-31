# SendingInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/eventing/src/Events.Producers/SendingInstrumentation.cs)

The spans of publishing an event and of each event host that sends it, and the count of the events a broker refused ( `launchpad.events.refusals`). They belong to the activity source and the meter of `Events.EventsInstrumentation`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class SendingInstrumentation
{
    // ...
}
```

## Methods

- [StartSend(string, string, string, PublishedEvent<TEvent>)](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers/sendinginstrumentation/methods.md#startsend-string-string-string-publishedevent-tevent) : `Activity?` `static` -- Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running now, so an event that is sent later, or from a background service, stays in the trace of its publish.
- [StartSend(string, string, OutgoingEvent)](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.events.producers/sendinginstrumentation/methods.md#startsend-string-string-outgoingevent) : `Activity?` `static` -- Starts the span of one event host sending an event an outbox kept. A transport calls it. The span belongs to the trace the event was published in, however long ago that was, and not to the outbox that sends it.
