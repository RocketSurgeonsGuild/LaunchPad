# InboxOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [InboxOptions](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events/inboxoptions.md)
- Kind: `Properties`
- Members: `4`

How the inboxes of an application record the events they handle, and for how long.

<a id="cleaninbackground"></a>

## CleanInBackground

- Name: `CleanInBackground`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/eventing/src/Foundation.Events/InboxOptions.cs)

Whether a background service of this application deletes older events from the inboxes, as it does by default. Without it something else has to call [IInboxCleaner.CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner/methods.md#cleanasync-cancellationtoken), such as the timer of an Azure Functions application, or the inboxes grow.

```csharp
public bool CleanInBackground { get; set; }
```

<a id="cleaninginterval"></a>

## CleaningInterval

- Name: `CleaningInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/eventing/src/Foundation.Events/InboxOptions.cs)

How often the background service does that, an hour by default. Every instance does it, which costs the database next to nothing when another has just done it.

```csharp
public TimeSpan CleaningInterval { get; set; }
```

<a id="isolationlevel"></a>

## IsolationLevel

- Name: `IsolationLevel`
- Modifiers: `get; set`
- Returns: `IsolationLevel`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/eventing/src/Foundation.Events/InboxOptions.cs)

How isolated the transaction is that every handler of a received event runs in, as it can't begin one of its own. The default is `IsolationLevel.ReadCommitted`. In a stricter one the database can refuse a statement or the commit because of another transaction, and the event is delivered again. A database can have to allow `IsolationLevel.Snapshot` first, as SQL Server's does, or not have it, as SQLite.

```csharp
public IsolationLevel IsolationLevel { get; set; }
```

<a id="retention"></a>

## Retention

- Name: `Retention`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/eventing/src/Foundation.Events/InboxOptions.cs)

How long an event is remembered, 7 days by default. One that is delivered again later than that is handled again, so it has to be longer than an event can stay with the broker after it was handled.

```csharp
public TimeSpan Retention { get; set; }
```
