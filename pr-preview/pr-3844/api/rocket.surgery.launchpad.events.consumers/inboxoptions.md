# InboxOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1589`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/InboxOptions.cs)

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

- [InboxOptions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/constructors.md#constructor)

## Properties

- [CleanInBackground](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#cleaninbackground) : `bool` `get; set` -- Whether a background service of this application deletes older events from the inboxes, as it does by default. Without it something else has to call [IInboxCleaner.CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/methods.md#cleanasync-cancellationtoken), such as another application with the same database, or the inboxes grow. An Azure Functions application with LaunchPad's timer for the inbox has no such service, whatever this says.
- [CleaningInterval](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#cleaninginterval) : `TimeSpan` `get; set` -- How often the background service does that, an hour by default. Every instance does it, which costs the database next to nothing when another has just done it.
- [IsolationLevel](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#isolationlevel) : `IsolationLevel` `get; set` -- How isolated the transaction is that every handler of a received event runs in, as it can't begin one of its own. The default is `IsolationLevel.ReadCommitted`. In a stricter one the database can refuse a statement or the commit because of another transaction, and the event is delivered again. A database can have to allow `IsolationLevel.Snapshot` first, as SQL Server's does, or not have it, as SQLite.
- [MaxMeasured](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#maxmeasured) : `int` `get; set` -- How far the events in the inbox are counted, 100,000 by default: an inbox with more says this many. It keeps a long inbox from being read as a whole each time.
- [MeasuringInterval](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#measuringinterval) : `TimeSpan` `get; set` -- How often an instance counts what is in the inbox while something listens to its metrics, a minute by default. Without a listener nothing is counted.
- [Retention](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#retention) : `TimeSpan` `get; set` -- How long an event is remembered, 7 days by default. One that is delivered again later than that is handled again, so it has to be longer than an event can stay with the broker after it was handled.
