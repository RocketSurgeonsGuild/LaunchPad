# EventReceiver

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Version: `2.0.1-beta.663`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.07caf6102a444e5474c089854ee3e780a5e47b7b/src/Foundation.Events.Receiving/EventReceiver.cs)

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

- [Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.receiving/eventreceiver/methods.md#create-iserviceprovider-string-func-tevent-incomingevent-trequest) : `IEventReceiver` `static` -- Makes the receiver of one event. It fails when the application can't handle the event at all, so that it is known at startup and not with the first message.
