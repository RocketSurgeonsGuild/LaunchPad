# IInboxStore

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/eventing/src/Events.Consumers/IInboxStore.cs)

Where an inbox is kept, as the one that cleans it sees it. A package for a database implements it, and registers it with [InboxRegistrationExtensions.TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxStore
{
    // ...
}
```

## Remarks

Recording an event is not part of it, as each database has its own way to do that with the handler's changes: that is an `Events.IEventInbox`2`.

## Methods

- [DeleteAsync(TimeSpan, int, CancellationToken)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers/iinboxstore/methods.md#deleteasync-timespan-int-cancellationtoken) : `Task<int>` `abstract` -- Deletes events that were handled longer ago than `retention`, by the store's clock. Several instances can do it at once.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers/iinboxstore/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in this database at all, when the application starts. The database may not be reachable yet, which is no reason to fail.
