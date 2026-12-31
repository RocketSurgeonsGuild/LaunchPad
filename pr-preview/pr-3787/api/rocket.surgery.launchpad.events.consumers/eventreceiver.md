# EventReceiver

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/eventing/src/Events.Consumers/EventReceiver.cs)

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

- [Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.consumers/eventreceiver/methods.md#create-iserviceprovider-string-func-tevent-incomingevent-trequest) : [IEventReceiver](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.consumers/ieventreceiver.md) `static` -- Makes the receiver of one event. It fails when the application can't handle the event at all, so that it is known at startup and not with the first message.
