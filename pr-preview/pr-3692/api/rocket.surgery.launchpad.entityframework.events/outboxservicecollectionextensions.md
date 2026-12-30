# OutboxServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1496`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3692-merge.Sha.5c7c7996ae17ecf6039525745f3ea8fbece04531/src/EntityFramework.Events/OutboxServiceCollectionExtensions.cs)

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

- [AddOutboxEvent(IServiceCollection, string, string, Func<IServiceProvider, IEventSender>)](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions/methods.md#addoutboxevent-iservicecollection-string-string-func-iserviceprovider-ieventsender) : `IServiceCollection` `extension` -- Keeps an event an event host lists in the outbox of `TContext`, adds the outbox to that context's model, pushes the events that go to connected clients once that context's changes are committed, and registers what sends it ( `Events.IOutboxSender`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host lists. Adding an event of a host again changes nothing.
