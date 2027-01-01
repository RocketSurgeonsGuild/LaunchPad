# InboxOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxOptions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/inboxoptions.md)
- Kind: `Properties`
- Members: `6`

How the inboxes of an application record the events they handle, and for how long.

<a id="cleaninbackground"></a>

## CleanInBackground

- Name: `CleanInBackground`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/InboxOptions.cs)

Whether a background service of this application deletes older events from the inboxes, as it does by default. Without it something else has to call [IInboxCleaner.CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/methods.md#cleanasync-cancellationtoken), such as another application with the same database, or the inboxes grow. An Azure Functions application with LaunchPad's timer for the inbox has no such service, whatever this says.

```csharp
public bool CleanInBackground { get; set; }
```

<a id="cleaninginterval"></a>

## CleaningInterval

- Name: `CleaningInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/InboxOptions.cs)

How often the background service does that, an hour by default. Every instance does it, which costs the database next to nothing when another has just done it.

```csharp
public TimeSpan CleaningInterval { get; set; }
```

<a id="isolationlevel"></a>

## IsolationLevel

- Name: `IsolationLevel`
- Modifiers: `get; set`
- Returns: `IsolationLevel`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/InboxOptions.cs)

How isolated the transaction is that every handler of a received event runs in, as it can't begin one of its own. The default is `IsolationLevel.ReadCommitted`. In a stricter one the database can refuse a statement or the commit because of another transaction, and the event is delivered again. A database can have to allow `IsolationLevel.Snapshot` first, as SQL Server's does, or not have it, as SQLite.

```csharp
public IsolationLevel IsolationLevel { get; set; }
```

<a id="maxmeasured"></a>

## MaxMeasured

- Name: `MaxMeasured`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/InboxOptions.cs)

How far the events in the inbox are counted, 100,000 by default: an inbox with more says this many. It keeps a long inbox from being read as a whole each time.

```csharp
public int MaxMeasured { get; set; }
```

<a id="measuringinterval"></a>

## MeasuringInterval

- Name: `MeasuringInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/InboxOptions.cs)

How often an instance counts what is in the inbox while something listens to its metrics, a minute by default. Without a listener nothing is counted.

```csharp
public TimeSpan MeasuringInterval { get; set; }
```

<a id="retention"></a>

## Retention

- Name: `Retention`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/InboxOptions.cs)

How long an event is remembered, 7 days by default. One that is delivered again later than that is handled again, so it has to be longer than an event can stay with the broker after it was handled.

```csharp
public TimeSpan Retention { get; set; }
```
