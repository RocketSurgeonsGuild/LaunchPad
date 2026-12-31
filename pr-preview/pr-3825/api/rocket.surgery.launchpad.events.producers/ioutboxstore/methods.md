# IOutboxStore Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IOutboxStore](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ioutboxstore.md)
- Kind: `Methods`
- Members: `11`

Where an outbox is kept, as the one that sends it sees it: the committed messages, and the lease that says which instance of the application sends them. A package for a database implements it, and registers it with [OutboxRegistrationExtensions.TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore).

<a id="deleteasync"></a>
<a id="deleteasync-ireadonlycollection-outboxmessage-cancellationtoken"></a>

## DeleteAsync(IReadOnlyCollection<OutboxMessage>, CancellationToken)

- Name: `DeleteAsync(IReadOnlyCollection<OutboxMessage>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Deletes messages that were sent. One that is gone already is no error.

```csharp
public interface IOutboxStore
{
    public abstract Task DeleteAsync(
        IReadOnlyCollection<OutboxMessage> messages,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `messages` ([IReadOnlyCollection<OutboxMessage>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md))
  The messages, as [IOutboxStore.ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readasync-int-ireadonlycollection-outboxroute-cancellationtoken) returned them.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task` -- A task that completes when none of them is read again.

<a id="deleterefusedasync"></a>
<a id="deleterefusedasync-timespan-int-cancellationtoken"></a>

## DeleteRefusedAsync(TimeSpan, int, CancellationToken)

- Name: `DeleteRefusedAsync(TimeSpan, int, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<int>`

Deletes the messages that were refused longest ago.

```csharp
public interface IOutboxStore
{
    public abstract Task<int> DeleteRefusedAsync(
        TimeSpan retention,
        int count,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `retention` (`TimeSpan`)
  How long ago they have to have been refused, by the store's clock.
- `count` (`int`)
  The most messages to delete.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task<int>` -- How many were deleted. Fewer than `count` means there are no others.

<a id="failasync"></a>
<a id="failasync-outboxmessage-bool-cancellationtoken"></a>

## FailAsync(OutboxMessage, bool, CancellationToken)

- Name: `FailAsync(OutboxMessage, bool, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Records that a message could not be sent: it adds one to [OutboxMessage.Attempts](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#attempts), and the message is read again.

```csharp
public interface IOutboxStore
{
    public abstract Task FailAsync(
        OutboxMessage message,
        bool isReported,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `message` ([OutboxMessage](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md))
  The message, as [IOutboxStore.ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readasync-int-ireadonlycollection-outboxroute-cancellationtoken) returned it.
- `isReported` (`bool`)
  Whether to set [OutboxMessage.ReportedAt](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#reportedat), as the failure is logged as an error now.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task` -- A task that completes when it was recorded.

<a id="measureasync"></a>
<a id="measureasync-int-cancellationtoken"></a>

## MeasureAsync(int, CancellationToken)

- Name: `MeasureAsync(int, CancellationToken)`
- Modifiers: `abstract`
- Returns: [Task<OutboxBacklog>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)

Counts the messages, for the metrics and the health check of the outbox. It is called again and again, also by instances that send nothing, so it must not read more than it needs for its answer.

```csharp
public interface IOutboxStore
{
    public abstract Task<OutboxBacklog> MeasureAsync(
        int most,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `most` (`int`)
  Where to stop counting. An outbox that has more says this many.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

[Task<OutboxBacklog>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md) -- What is in the outbox.

<a id="readasync"></a>
<a id="readasync-int-ireadonlycollection-outboxroute-cancellationtoken"></a>

## ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)

- Name: `ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)`
- Modifiers: `abstract`
- Returns: [Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md)

Reads the first messages to send, in their order: committed, and not refused.

```csharp
public interface IOutboxStore
{
    public abstract Task<IReadOnlyList<OutboxMessage>> ReadAsync(
        int count,
        IReadOnlyCollection<OutboxRoute> except,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `count` (`int`)
  The most messages to return. Fewer than that means there are no others.
- `except` ([IReadOnlyCollection<OutboxRoute>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxroute.md))
  The events to leave out.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

[Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) -- The messages.

<a id="readrefusedasync"></a>
<a id="readrefusedasync-int-outboxmessage-cancellationtoken"></a>

## ReadRefusedAsync(int, OutboxMessage?, CancellationToken)

- Name: `ReadRefusedAsync(int, OutboxMessage?, CancellationToken)`
- Modifiers: `abstract`
- Returns: [Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md)

Reads refused messages, the ones first that were refused first.

```csharp
public interface IOutboxStore
{
    public abstract Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(
        int count,
        OutboxMessage? after,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `count` (`int`)
  The most messages to return. Fewer than that means there are no others.
- `after` ([OutboxMessage?](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md))
  The last message of the call before, to go on behind it, or null to begin.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

[Task<IReadOnlyList<OutboxMessage>>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) -- The messages.

<a id="refuseasync"></a>
<a id="refuseasync-outboxmessage-string-cancellationtoken"></a>

## RefuseAsync(OutboxMessage, string, CancellationToken)

- Name: `RefuseAsync(OutboxMessage, string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Sets a message aside that the broker refused: it stays, with [OutboxMessage.RefusedAt](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat) and [OutboxMessage.RefusedReason](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason), and is not read again.

```csharp
public interface IOutboxStore
{
    public abstract Task RefuseAsync(
        OutboxMessage message,
        string reason,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `message` ([OutboxMessage](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage.md))
  The message, as [IOutboxStore.ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readasync-int-ireadonlycollection-outboxroute-cancellationtoken) returned it.
- `reason` (`string`)
  Why the broker refused it.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task` -- A task that completes when the message is set aside.

<a id="releaseleaseasync"></a>
<a id="releaseleaseasync-guid-cancellationtoken"></a>

## ReleaseLeaseAsync(Guid, CancellationToken)

- Name: `ReleaseLeaseAsync(Guid, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Ends the lease, so that another instance doesn't wait for it to run out. It does nothing when `holder` doesn't have it.

```csharp
public interface IOutboxStore
{
    public abstract Task ReleaseLeaseAsync(
        Guid holder,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `holder` (`Guid`)
  Who gives it up.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task` -- A task that completes when the lease has ended.

<a id="resendrefusedasync"></a>
<a id="resendrefusedasync-string-cancellationtoken"></a>

## ResendRefusedAsync(string?, CancellationToken)

- Name: `ResendRefusedAsync(string?, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<int>`

Makes refused messages ones that [IOutboxStore.ReadAsync(int, IReadOnlyCollection<OutboxRoute>, CancellationToken)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/ioutboxstore/methods.md#readasync-int-ireadonlycollection-outboxroute-cancellationtoken) returns again, as they were before they failed for the first time: without [OutboxMessage.RefusedAt](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedat), [OutboxMessage.RefusedReason](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#refusedreason), [OutboxMessage.Attempts](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#attempts) and [OutboxMessage.ReportedAt](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.producers/outboxmessage/properties.md#reportedat).

```csharp
public interface IOutboxStore
{
    public abstract Task<int> ResendRefusedAsync(
        string? eventId,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `eventId` (`string?`)
  The ID of the event, of which each event host has a message, or null for every refused message.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task<int>` -- How many messages there were.

<a id="takeleaseasync"></a>
<a id="takeleaseasync-guid-timespan-cancellationtoken"></a>

## TakeLeaseAsync(Guid, TimeSpan, CancellationToken)

- Name: `TakeLeaseAsync(Guid, TimeSpan, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<bool>`

Takes the lease when nobody has it or it has ended, or renews it when `holder` has it. Of several instances that ask at once only one may get it.

```csharp
public interface IOutboxStore
{
    public abstract Task<bool> TakeLeaseAsync(
        Guid holder,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `holder` (`Guid`)
  Who asks: an ID each sender makes for itself.
- `duration` (`TimeSpan`)
  How long the lease lasts from now on.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task<bool>` -- Whether `holder` has the lease now.

<a id="verifyasync"></a>
<a id="verifyasync-cancellationtoken"></a>

## VerifyAsync(CancellationToken)

- Name: `VerifyAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Checks that the outbox can be sent from this database at all, when the application starts. The database may not be reachable yet, which is no reason to fail.

```csharp
public interface IOutboxStore
{
    public abstract Task VerifyAsync(
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task` -- A task that completes when it was checked.

## Exceptions

- `NotSupportedException` -- The application is set up with a database the store doesn't support.
- `InvalidOperationException` -- The database lacks a setting it needs.
