# InboxOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1675`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/eventing/src/Foundation.Events/InboxOptions.cs)

How the inboxes of an application record the events they handle, and for how long.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class InboxOptions
{
    // ...
}
```

## Constructors

- [InboxOptions](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events/inboxoptions/constructors.md#constructor)

## Properties

- [CleanInBackground](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#cleaninbackground) : `bool` `get; set` -- Whether a background service of this application deletes older events from the inboxes, as it does by default. Without it something else has to call [IInboxCleaner.CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner/methods.md#cleanasync-cancellationtoken), such as the timer of an Azure Functions application, or the inboxes grow.
- [CleaningInterval](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#cleaninginterval) : `TimeSpan` `get; set` -- How often the background service does that, an hour by default. Every instance does it, which costs the database next to nothing when another has just done it.
- [IsolationLevel](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#isolationlevel) : `IsolationLevel` `get; set` -- How isolated the transaction is that every handler of a received event runs in, as it can't begin one of its own. The default is `IsolationLevel.ReadCommitted`. In a stricter one the database can refuse a statement or the commit because of another transaction, and the event is delivered again. A database can have to allow `IsolationLevel.Snapshot` first, as SQL Server's does, or not have it, as SQLite.
- [Retention](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention) : `TimeSpan` `get; set` -- How long an event is remembered, 7 days by default. One that is delivered again later than that is handled again, so it has to be longer than an event can stay with the broker after it was handled.
