# IInboxStore

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1677`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/eventing/src/Foundation.Events/IInboxStore.cs)

Where an inbox is kept, as the one that cleans it sees it. A package for a database implements it, and registers it with [InboxRegistrationExtensions.TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore).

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

- [DeleteAsync(TimeSpan, int, CancellationToken)](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events/iinboxstore/methods.md#deleteasync-timespan-int-cancellationtoken) : `Task<int>` `abstract` -- Deletes events that were handled longer ago than `retention`, by the store's clock. Several instances can do it at once.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events/iinboxstore/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in this database at all, when the application starts. The database may not be reachable yet, which is no reason to fail.
