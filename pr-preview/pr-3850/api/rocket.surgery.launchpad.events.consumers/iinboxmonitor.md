# IInboxMonitor

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers/IInboxMonitor.cs)

Counts what is in every inbox of the application for its metrics. A background service asks for it again and again. Where that was taken out with [InboxRegistrationExtensions.RemoveInboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#removeinboxbackgroundservices-iservicecollection), whatever cleans the inbox now and then calls it afterwards, such as the timer of an Azure Functions application.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxMonitor
{
    // ...
}
```

## Methods

- [MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/iinboxmonitor/methods.md#measureasync-timespan-cancellationtoken) : `Task` `abstract` -- Counts what is in each inbox now, if something listens to the metrics. An inbox that can't be read has none until it can be, which is logged and is no exception.
