# IOutboxStore

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Producers/IOutboxStore.cs)

Where an outbox is kept, as the one that sends it sees it: the committed messages, and the lease that says which instance of the application sends them. A package for a database implements it, and registers it with [OutboxRegistrationExtensions.TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IOutboxStore
{
    // ...
}
```

## Remarks

Putting messages in is not part of it, as each database has its own way to save them with the application's changes: that is an [IEventOutbox](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ieventoutbox.md).

Every time it compares or stores has to come from one clock, the database's: the clocks of two instances can disagree by more than the lease. It is called by one caller at a time, except for [IOutboxStore.ReadRefusedAsync(int, OutboxMessage?, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readrefusedasync-int-outboxmessage-cancellationtoken) and [IOutboxStore.ResendRefusedAsync(string?, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#resendrefusedasync-string-cancellationtoken), which the application can call whenever it wants to, and [IOutboxStore.MeasureAsync(int, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#measureasync-int-cancellationtoken).

## Methods

- [DeleteAsync(IReadOnlyCollection<OutboxMessage>, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#deleteasync-ireadonlycollection-outboxmessage-cancellationtoken) : `Task` `abstract` -- Deletes messages that were sent. One that is gone already is no error.
- [DeleteRefusedAsync(TimeSpan, int, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#deleterefusedasync-timespan-int-cancellationtoken) : `Task<int>` `abstract` -- Deletes the messages that were refused longest ago.
- [FailAsync(OutboxMessage, bool, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#failasync-outboxmessage-bool-cancellationtoken) : `Task` `abstract` -- Records that a message could not be sent: it adds one to [OutboxMessage.Attempts](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#attempts), and the message is read again.
- [MeasureAsync(int, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#measureasync-int-cancellationtoken) : [Task<OutboxBacklog>](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md) `abstract` -- Counts the messages, for the metrics and the health check of the outbox. It is called again and again, also by instances that send nothing, so it must not read more than it needs for its answer.
- [ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readasync-int-ireadonlycollection-outboxroute-cancellationtoken) : [Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) `abstract` -- Reads the first messages to send, in their order: committed, and not refused.
- [ReadRefusedAsync(int, OutboxMessage?, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readrefusedasync-int-outboxmessage-cancellationtoken) : [Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) `abstract` -- Reads refused messages, the ones first that were refused first.
- [RefuseAsync(OutboxMessage, string, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#refuseasync-outboxmessage-string-cancellationtoken) : `Task` `abstract` -- Sets a message aside that the broker refused: it stays, with [OutboxMessage.RefusedAt](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat) and [OutboxMessage.RefusedReason](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason), and is not read again.
- [ReleaseLeaseAsync(Guid, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#releaseleaseasync-guid-cancellationtoken) : `Task` `abstract` -- Ends the lease, so that another instance doesn't wait for it to run out. It does nothing when `holder` doesn't have it.
- [ResendRefusedAsync(string?, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#resendrefusedasync-string-cancellationtoken) : `Task<int>` `abstract` -- Makes refused messages ones that [IOutboxStore.ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readasync-int-ireadonlycollection-outboxroute-cancellationtoken) returns again, as they were before they failed for the first time: without [OutboxMessage.RefusedAt](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat), [OutboxMessage.RefusedReason](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason), [OutboxMessage.Attempts](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#attempts) and [OutboxMessage.ReportedAt](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#reportedat).
- [TakeLeaseAsync(Guid, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#takeleaseasync-guid-timespan-cancellationtoken) : `Task<bool>` `abstract` -- Takes the lease when nobody has it or it has ended, or renews it when `holder` has it. Of several instances that ask at once only one may get it.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the outbox can be sent from this database at all, when the application starts. The database may not be reachable yet, which is no reason to fail.
