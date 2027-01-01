# IOutboxSender Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IOutboxSender](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/ioutboxsender.md)
- Kind: `Methods`
- Members: `4`

Sends the committed events of one outbox to their brokers, wherever the outbox is kept. An application has one for each of its outboxes: ask for an `Generic.IEnumerable`1` of it.

<a id="releaseasync"></a>

## ReleaseAsync

- Name: `ReleaseAsync`
- Modifiers: `abstract`
- Returns: `Task`

Gives the lease up, so that another sender doesn't wait for it to end. When that fails it is logged.

```csharp
public interface IOutboxSender
{
    public abstract Task ReleaseAsync()
    {
        // ...
    }
}
```

## Returns

`Task` -- A task that completes when the lease was given up.

<a id="sendallasync"></a>
<a id="sendallasync-cancellationtoken"></a>

## SendAllAsync(CancellationToken)

- Name: `SendAllAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Sends every event that waits, and gives the lease up. It does nothing when another sender has the lease.

```csharp
public interface IOutboxSender
{
    public abstract Task SendAllAsync(
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `cancellationToken` (`CancellationToken`)
  The cancellation token. What is on its way to the broker is still waited for, for [IEventSender.MaxSendDuration](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/ieventsender/properties.md#maxsendduration) at most, and nothing else is sent.

## Returns

`Task` -- A task that completes when there is nothing left that can be sent now.

## Exceptions

- `OperationCanceledException` -- It was cancelled before it had sent everything. What is left stays in the outbox.

## Remarks

An event that can't be sent stays in the outbox for the next call and is no exception; the exceptions are the database's.

<a id="sendbatchasync"></a>
<a id="sendbatchasync-cancellationtoken"></a>

## SendBatchAsync(CancellationToken)

- Name: `SendBatchAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<TimeSpan>`

Sends the next events, if this sender has the outbox's lease or can get it, and keeps the lease.

```csharp
public interface IOutboxSender
{
    public abstract Task<TimeSpan> SendBatchAsync(
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `cancellationToken` (`CancellationToken`)
  The cancellation token. What is on its way to the broker is still waited for, for [IEventSender.MaxSendDuration](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers/ieventsender/properties.md#maxsendduration) at most, and nothing else is sent.

## Returns

`Task<TimeSpan>` -- How long to wait before the next call; nothing when there may be more events to send now.

## Exceptions

- `OperationCanceledException` -- It was cancelled before it had sent the events it read, which stay in the outbox.

## Remarks

An event that can't be sent stays in the outbox and is no exception; the exceptions are the database's.

<a id="verifyasync"></a>
<a id="verifyasync-cancellationtoken"></a>

## VerifyAsync(CancellationToken)

- Name: `VerifyAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Checks the settings of the outbox and of what it sends with. The application does it when it starts, whoever sends.

```csharp
public interface IOutboxSender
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

`Task` -- A task that completes when they were checked.

## Exceptions

- `InvalidOperationException` -- Sending can take longer than the lease lasts, or the database lacks a setting the outbox needs.
- `NotSupportedException` -- The outbox can't be sent from the application's database.
