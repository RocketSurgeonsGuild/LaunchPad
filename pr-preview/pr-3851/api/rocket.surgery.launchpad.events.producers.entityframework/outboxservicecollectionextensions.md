# OutboxServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.entityframework.md)
- Version: `2.0.1-pr.1617`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Producers.EntityFramework/OutboxServiceCollectionExtensions.cs)

Registers the outbox of event hosts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

public static class OutboxServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddOutboxEvents(IServiceCollection, EventHostMetadata, Func<IServiceProvider, EventListing, IEventSender>)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.entityframework/outboxservicecollectionextensions/methods.md#addoutboxevents-iservicecollection-eventhostmetadata-func-iserviceprovider-eventlisting-ieventsender) : `IServiceCollection` `extension` -- Keeps the events an event host sends in the outbox of `TContext`, adds the outbox to that context's model, and registers what sends each event ( `Events.IOutboxSender`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it, once for each host.
