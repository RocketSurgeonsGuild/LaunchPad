# OutboxServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-beta.685`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/EntityFramework.Events/OutboxServiceCollectionExtensions.cs)

Registers the outbox of event hosts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public static class OutboxServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddOutboxEvent(IServiceCollection, string, string, Func<IServiceProvider, IEventSender>)](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions/methods.md#addoutboxevent-iservicecollection-string-string-func-iserviceprovider-ieventsender) : `IServiceCollection` `extension` -- Keeps an event an event host lists in the outbox of `TContext`, adds the outbox to that context's model, pushes the events that go to connected clients once that context's changes are committed, and registers what sends it ( `Events.IOutboxSender`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host lists. Adding an event of a host again changes nothing.
