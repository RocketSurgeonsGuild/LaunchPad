# EventReceiver Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Type: [EventReceiver](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.receiving/eventreceiver.md)
- Kind: `Methods`
- Members: `1`

Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives.

<a id="create"></a>
<a id="create-iserviceprovider-string-func-tevent-incomingevent-trequest"></a>

## Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)

- Name: `Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)`
- Modifiers: `static`
- Returns: `IEventReceiver`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events.Receiving/EventReceiver.cs#L36-L42)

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

`IEventReceiver` -- The receiver.

## Exceptions

- `NotSupportedException` -- No JSON context has metadata for the event, or no JSON can be read as one.
- `InvalidOperationException` -- The application has no mediator.
