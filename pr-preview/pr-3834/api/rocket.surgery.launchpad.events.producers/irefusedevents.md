# IRefusedEvents

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1575`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3834-merge.Sha.7d739c2bf9387d3b0973ce580c7233e624027be8/eventing/src/Events.Producers/IRefusedEvents.cs)

The events of one outbox that the broker refused, such as one that is too large for its topic. They stay in the outbox for [OutboxOptions.RefusedRetention](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#refusedretention), and are sent again only when the application asks for it here. An application has one for each of its outboxes: ask for an `Generic.IEnumerable`1` of it when there are several.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IRefusedEvents
{
    // ...
}
```

## Remarks

An event that could not be sent for another reason, such as a broker that is away or a topic that is missing, isn't refused: it is tried again until it is sent.

## Properties

- [Outbox](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/irefusedevents/properties.md#outbox) : `string` `abstract` `get` -- The outbox's name: with Entity Framework Core, the type of the DbContext.

## Methods

- [ListAsync(int, OutboxMessage?, CancellationToken)](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/irefusedevents/methods.md#listasync-int-outboxmessage-cancellationtoken) : [Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) `abstract` -- Lists the refused events, the ones first that were refused first. [OutboxMessage.RefusedReason](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason) says why, and [OutboxMessage.RefusedAt](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat) when.
- [ResendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/irefusedevents/methods.md#resendallasync-cancellationtoken) : `Task<int>` `abstract` -- Has every refused event sent again, each with the ID it was published with.
- [ResendAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.events.producers/irefusedevents/methods.md#resendasync-string-cancellationtoken) : `Task<bool>` `abstract` -- Has one refused event sent again, with the ID it was published with, on every event host whose broker refused it.
