# Received<TEvent>

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Version: `2.0.1-pr.1685`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events.Receiving/Received.cs)
- Implements: `IRequest<Outcome>`, [IReceivedEvent](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent.md), `IEquatable<Received<TEvent>>`

The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an `Events.Outcome`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public abstract record Received<TEvent>
    : Keryx.IRequest<Rocket.Surgery.LaunchPad.Events.Outcome>,
      Rocket.Surgery.LaunchPad.Events.IReceivedEvent,
      System.IEquatable<Rocket.Surgery.LaunchPad.Events.Received<TEvent>>
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TEvent` -- The event's type.

## Remarks

The derived type takes the event and nothing else. LaunchPad makes one for each delivery and sets what the message says about it.

## Properties

- [DeliveryCount](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/properties.md#deliverycount) : `int` `get; init` -- How often the event was delivered, this delivery included: 1 for the first.
- [Event](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/properties.md#event) : `TEvent` `get; init` -- The event.
- [Id](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/properties.md#id) : `string` `get; init` -- The ID of the publish, the same for every delivery of the event. It is unique for one [IReceivedEvent.Source](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent/properties.md#source).
- [Source](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/properties.md#source) : `string?` `get; init` -- Which application published the event, as a CloudEvents `source`, or null when the message doesn't say it.
- [Subscription](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/properties.md#subscription) : `string?` `get; init` -- The subscription the event was received from, as the event host that receives it names it, or null when no event host did.
- [Time](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/properties.md#time) : `DateTimeOffset?` `get; init` -- When the event was published, or null when the message doesn't say it.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#clone) : [Received<TEvent>](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md) `abstract`
- [Deconstruct(TEvent)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#deconstruct-tevent)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Received<TEvent>)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#equals-received-tevent) : `bool` `virtual` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(Received<TEvent>, Received<TEvent>)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#op-equality-received-tevent-received-tevent) : `bool` `static`
- [op_Inequality(Received<TEvent>, Received<TEvent>)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#op-inequality-received-tevent-received-tevent) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.receiving/received-1/methods.md#tostring) : `string` -- Returns a string that represents the current object.

## Examples

```csharp
public static partial class OnPaymentSettled
{
    public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);

    private static async ValueTask<Outcome> Handle(Message message, Orders orders, CancellationToken cancellationToken)
    {
        await orders.Settle(message.Event.OrderId, cancellationToken);
        return new Done();
    }
}
```
