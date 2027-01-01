# IInboxStore

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Consumers/IInboxStore.cs)

Where an inbox is kept, as the one that cleans and counts it sees it. A package for a database implements it, and registers it with [InboxRegistrationExtensions.TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxStore
{
    // ...
}
```

## Remarks

Recording an event is not part of it, as each database has its own way to do that with the handler's changes: that is an `Events.IEventInbox`1`.

## Methods

- [DeleteAsync(TimeSpan, int, CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxstore/methods.md#deleteasync-timespan-int-cancellationtoken) : `Task<int>` `abstract` -- Deletes events that were handled longer ago than `retention`, by the store's clock. Several instances can do it at once.
- [MeasureAsync(int, CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxstore/methods.md#measureasync-int-cancellationtoken) : [Task<InboxContents>](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md) `abstract` -- Counts the events, for the metrics of the inbox. It is called again and again by every instance, so it must not read more than it needs for its answer.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxstore/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in this database at all, when the application starts. The database may not be reachable yet, which is no reason to fail.
