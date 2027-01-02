# EventReceiver Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [EventReceiver](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/eventreceiver.md)
- Kind: `Methods`
- Members: `1`

Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives, and a test does for a handler without a broker.

<a id="create"></a>
<a id="create-iserviceprovider-string-func-tevent-incomingevent-trequest"></a>

## Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)

- Name: `Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)`
- Modifiers: `static`
- Returns: [IEventReceiver](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/ieventreceiver.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers/EventReceiver.cs#L48-L54)

Makes the receiver of one event. It fails when the application can't handle the event at all, so that it is known at startup and not with the first message.

```csharp
public static class EventReceiver
{
    public static IEventReceiver Create<TEvent, TRequest>(
        IServiceProvider services,
        string eventName,
        Func<TEvent, IncomingEvent, TRequest> request)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  The application's services.
- `eventName` (`string`)
  The event's name on the wire.
- `request` (`Func<TEvent, IncomingEvent, TRequest>`)
  Makes the request of a delivery.

## Returns

[IEventReceiver](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/ieventreceiver.md) -- The receiver.

## Exceptions

- `NotSupportedException` -- No JSON context has metadata for the event, or no JSON can be read as one.
- `InvalidOperationException` -- The application has no mediator.
