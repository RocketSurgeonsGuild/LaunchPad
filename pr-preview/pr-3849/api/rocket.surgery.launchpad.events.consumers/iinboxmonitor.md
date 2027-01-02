# IInboxMonitor

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers/IInboxMonitor.cs)

Counts what is in every inbox of the application for its metrics. A background service asks for it again and again. Where that was taken out with [InboxRegistrationExtensions.RemoveInboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#removeinboxbackgroundservices-iservicecollection), whatever cleans the inbox now and then calls it afterwards, such as the timer of an Azure Functions application.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxMonitor
{
    // ...
}
```

## Methods

- [MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/iinboxmonitor/methods.md#measureasync-timespan-cancellationtoken) : `Task` `abstract` -- Counts what is in each inbox now, if something listens to the metrics. An inbox that can't be read has none until it can be, which is logged and is no exception.
