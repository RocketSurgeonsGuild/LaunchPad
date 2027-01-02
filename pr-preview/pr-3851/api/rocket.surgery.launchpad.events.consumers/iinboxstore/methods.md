# IInboxStore Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [IInboxStore](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/iinboxstore.md)
- Kind: `Methods`
- Members: `3`

Where an inbox is kept, as the one that cleans and counts it sees it. A package for a database implements it, and registers it with [InboxRegistrationExtensions.TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore).

<a id="deleteasync"></a>
<a id="deleteasync-timespan-int-cancellationtoken"></a>

## DeleteAsync(TimeSpan, int, CancellationToken)

- Name: `DeleteAsync(TimeSpan, int, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task<int>`

Deletes events that were handled longer ago than `retention`, by the store's clock. Several instances can do it at once.

```csharp
public interface IInboxStore
{
    public abstract Task<int> DeleteAsync(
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
  How long an event stays.
- `count` (`int`)
  The most events to delete.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task<int>` -- How many were deleted. Fewer than `count` means there are no others, or that another instance is deleting them.

<a id="measureasync"></a>
<a id="measureasync-int-cancellationtoken"></a>

## MeasureAsync(int, CancellationToken)

- Name: `MeasureAsync(int, CancellationToken)`
- Modifiers: `abstract`
- Returns: [Task<InboxContents>](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)

Counts the events, for the metrics of the inbox. It is called again and again by every instance, so it must not read more than it needs for its answer.

```csharp
public interface IInboxStore
{
    public abstract Task<InboxContents> MeasureAsync(
        int most,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `most` (`int`)
  Where to stop counting. An inbox that has more says this many.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

[Task<InboxContents>](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md) -- What is in the inbox.

<a id="verifyasync"></a>
<a id="verifyasync-cancellationtoken"></a>

## VerifyAsync(CancellationToken)

- Name: `VerifyAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Checks that the inbox can be kept in this database at all, when the application starts. The database may not be reachable yet, which is no reason to fail.

```csharp
public interface IInboxStore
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
