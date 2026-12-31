# OutboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/eventing/src/Events.Producers/OutboxRegistrationExtensions.cs)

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

- [TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore) : `bool` `extension` -- Adds an outbox, with an [IOutboxSender](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ioutboxsender.md), an [IRefusedEvents](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/irefusedevents.md) and a health check of its own, and the background services that send and measure every outbox of the application.
- [TryAddOutboxRoute(IServiceCollection, string, OutboxRoute, Func<IServiceProvider, IEventSender>)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutboxroute-iservicecollection-string-outboxroute-func-iserviceprovider-ieventsender) : `bool` `extension` -- Says what sends an event that is kept in an outbox.
