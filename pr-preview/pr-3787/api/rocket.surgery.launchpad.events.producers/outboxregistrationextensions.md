# OutboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1796`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/eventing/src/Events.Producers/OutboxRegistrationExtensions.cs)

Registers an outbox and what sends it. A package that keeps outboxes in a database calls it; an application calls that package.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class OutboxRegistrationExtensions
{
    // ...
}
```

## Methods

- [TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore) : `bool` `extension` -- Adds an outbox, with an [IOutboxSender](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/ioutboxsender.md) and an [IRefusedEvents](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/irefusedevents.md) of its own and the background service that sends every outbox of the application.
- [TryAddOutboxRoute(IServiceCollection, string, OutboxRoute, Func<IServiceProvider, IEventSender>)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutboxroute-iservicecollection-string-outboxroute-func-iserviceprovider-ieventsender) : `bool` `extension` -- Says what sends an event that is kept in an outbox.
