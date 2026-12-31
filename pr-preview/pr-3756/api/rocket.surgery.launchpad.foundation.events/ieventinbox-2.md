# IEventInbox<TRequest, TResponse>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1715`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/IEventInbox.cs)

Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx host asks for it once the event is valid.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventInbox<TRequest, TResponse>
{
    // ...
}
```

## Type Parameters

- `TRequest` -- The request of the received event.
- `TResponse` -- What its handler answers, an [Outcome](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/outcome.md).

## Remarks

A service of the delivery's scope, and one for each subscription an event is received from: two of an application's subscriptions can get the same event, and both handle it. Without one for its subscription an event is handled as often as it is delivered.

## Properties

- [Subscription](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ieventinbox-2/properties.md#subscription) : `string` `abstract` `get` -- The subscription whose events this is for.

## Methods

- [HandleAsync(string, string?, Func<CancellationToken, ValueTask<TResponse>>, CancellationToken)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ieventinbox-2/methods.md#handleasync-string-string-func-cancellationtoken-valuetask-tresponse-cancellationtoken) : `ValueTask<TResponse>` `abstract` -- Runs the handler of an event in a transaction that records the event too, unless it is recorded already. The transaction is committed only when the handler answers [Done](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/done.md). After any other answer or an exception nothing of it is left, and the event can be delivered again.
