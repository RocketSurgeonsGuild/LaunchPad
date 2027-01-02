# EventReceiver

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1617`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Consumers/EventReceiver.cs)

Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives, and a test does for a handler without a broker.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class EventReceiver
{
    // ...
}
```

## Remarks

What it is given counts as delivered: no access rule is asked, and the handler runs as the service its request names. So never call it with what came from outside, such as the body of an HTTP request.

## Methods

- [Create(IServiceProvider, string, Func<TEvent, IncomingEvent, TRequest>)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/eventreceiver/methods.md#create-iserviceprovider-string-func-tevent-incomingevent-trequest) : [IEventReceiver](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/ieventreceiver.md) `static` -- Makes the receiver of one event. It fails when the application can't handle the event at all, so that it is known at startup and not with the first message.

## Examples

```csharp
var receiver = EventReceiver.Create<PaymentSettled, OnPaymentSettled.Message>(services, "payment.settled", (settled, incoming) => new(settled) { Id = incoming.Id });
var outcome = await receiver.ReceiveAsync(new() { Id = "1", Name = "payment.settled", Content = json }, cancellationToken);
```
