# IEventInbox<TRequest>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers/IEventInbox.cs)

Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx host asks for it once the event is valid.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventInbox<TRequest>
{
    // ...
}
```

## Type Parameters

- `TRequest` -- The request of the received event.

## Remarks

A service of the delivery's scope, and one for each subscription an event is received from: two of an application's subscriptions can get the same event, and both handle it. Without one for its subscription an event is handled as often as it is delivered.

## Properties

- [Subscription](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/ieventinbox-1/properties.md#subscription) : `string` `abstract` `get` -- The subscription whose events this is for.

## Methods

- [HandleAsync(IReceivedEvent, Func<CancellationToken, ValueTask<Outcome>>, CancellationToken)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/ieventinbox-1/methods.md#handleasync-ireceivedevent-func-cancellationtoken-valuetask-outcome-cancellationtoken) : `ValueTask<Outcome>` `abstract` -- Runs the handler of an event in a transaction that records the event too, unless it is recorded already. The transaction is committed only when the handler answers [Done](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/done.md). After any other answer or an exception nothing of it is left, and the event can be delivered again.
