# IInboxCleaner Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [IInboxCleaner](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner.md)
- Kind: `Methods`
- Members: `2`

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#cleaninbackground) is off, or the timer of an Azure Functions application in its place.

<a id="cleanasync"></a>
<a id="cleanasync-cancellationtoken"></a>

## CleanAsync(CancellationToken)

- Name: `CleanAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Deletes every event that is too old.

```csharp
public interface IInboxCleaner
{
    public abstract Task CleanAsync(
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

`Task` -- A task that completes when none is left.

<a id="verifyasync"></a>
<a id="verifyasync-cancellationtoken"></a>

## VerifyAsync(CancellationToken)

- Name: `VerifyAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Checks that the inbox can be kept in the application's database at all.

```csharp
public interface IInboxCleaner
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

- `NotSupportedException` -- The application is set up with a database the inbox doesn't support.
- `InvalidOperationException` -- The database lacks a setting it needs.
