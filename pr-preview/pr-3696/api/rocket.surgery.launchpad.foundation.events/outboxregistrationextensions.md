# OutboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1506`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/Foundation.Events/OutboxRegistrationExtensions.cs)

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

- [TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore) : `bool` `extension` -- Adds an outbox, with an [IOutboxSender](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/ioutboxsender.md) of its own and the background service that sends every outbox of the application.
- [TryAddOutboxRoute(IServiceCollection, string, OutboxRoute, Func<IServiceProvider, IEventSender>)](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/outboxregistrationextensions/methods.md#tryaddoutboxroute-iservicecollection-string-outboxroute-func-iserviceprovider-ieventsender) : `bool` `extension` -- Says what sends an event that is kept in an outbox.
