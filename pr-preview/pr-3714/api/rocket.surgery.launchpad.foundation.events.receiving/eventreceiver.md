# EventReceiver

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Version: `2.0.1-pr.1655`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.3082c7062c1bd79b5c4ccd6ef5d5cfc49a5e190d/eventing/src/Foundation.Events.Receiving/EventReceiver.cs)

Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventReceiver
{
    // ...
}
```

## Methods

- [Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving/eventreceiver/methods.md#create-iserviceprovider-string-func-tevent-incomingevent-trequest) : `IEventReceiver` `static` -- Makes the receiver of one event. It fails when the application can't handle the event at all, so that it is known at startup and not with the first message.
