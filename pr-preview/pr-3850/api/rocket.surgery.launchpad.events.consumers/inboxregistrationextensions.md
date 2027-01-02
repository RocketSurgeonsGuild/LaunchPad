# InboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers/InboxRegistrationExtensions.cs)

Registers an inbox and what cleans it. A package that keeps inboxes in a database calls it; an application calls that package.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class InboxRegistrationExtensions
{
    // ...
}
```

## Methods

- [RemoveInboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#removeinboxbackgroundservices-iservicecollection) : `IServiceCollection` `extension` -- Leaves the background services that clean and measure the inboxes out of the application, also for an inbox that is added later: for a place to run that stops an application while it has nothing to do, such as Azure Functions. Something else has to call [IInboxCleaner.CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/methods.md#cleanasync-cancellationtoken) there, or the inboxes grow, and [IInboxMonitor.MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/iinboxmonitor/methods.md#measureasync-timespan-cancellationtoken), or they have no metrics.
- [TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore) : `bool` `extension` -- Adds an inbox, with an [IInboxCleaner](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner.md) of its own and the background services that clean and measure every inbox of the application, unless [InboxRegistrationExtensions.RemoveInboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#removeinboxbackgroundservices-iservicecollection) was called.
