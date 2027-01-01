# OutboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Producers/OutboxRegistrationExtensions.cs)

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

- [RemoveOutboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#removeoutboxbackgroundservices-iservicecollection) : `IServiceCollection` `extension` -- Leaves the background services that send and measure the outboxes out of the application, also for an outbox that is added later: for a place to run that stops an application while it has nothing to do, such as Azure Functions. Something else has to call [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxsender/methods.md#sendallasync-cancellationtoken) there, or nothing is sent, and [IOutboxMonitor.MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxmonitor/methods.md#measureasync-timespan-cancellationtoken), or the outboxes have no metrics. The settings of an outbox are then checked when it is sent for the first time.
- [TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore) : `bool` `extension` -- Adds an outbox, with an [IOutboxSender](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxsender.md), an [IRefusedEvents](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/irefusedevents.md) and a health check of its own, and the background services that send and measure every outbox of the application, unless [OutboxRegistrationExtensions.RemoveOutboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#removeoutboxbackgroundservices-iservicecollection) was called.
- [TryAddOutboxRoute(IServiceCollection, string, OutboxRoute, Func<IServiceProvider, IEventSender>)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutboxroute-iservicecollection-string-outboxroute-func-iserviceprovider-ieventsender) : `bool` `extension` -- Says what sends an event that is kept in an outbox.
