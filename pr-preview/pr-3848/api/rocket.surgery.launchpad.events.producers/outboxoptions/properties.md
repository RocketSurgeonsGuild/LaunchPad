# OutboxOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxOptions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions.md)
- Kind: `Properties`
- Members: `10`

How the outboxes of an application are sent.

<a id="batchsize"></a>

## BatchSize

- Name: `BatchSize`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How many events are read from the outbox at a time, 100 by default.

```csharp
public int BatchSize { get; set; }
```

<a id="leaseduration"></a>

## LeaseDuration

- Name: `LeaseDuration`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for that. It has to be longer than a transport may take for one send ( [IEventSender.MaxSendDuration](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventsender/properties.md#maxsendduration)).

```csharp
public TimeSpan LeaseDuration { get; set; }
```

<a id="maxmeasured"></a>

## MaxMeasured

- Name: `MaxMeasured`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How far the events in the outbox are counted, 10,000 by default: an outbox with more says this many. It keeps a long outbox from being read as a whole each time.

```csharp
public int MaxMeasured { get; set; }
```

<a id="maxretrydelay"></a>

## MaxRetryDelay

- Name: `MaxRetryDelay`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts with a second and doubles the wait each time. Nothing is ever given up because of it.

```csharp
public TimeSpan MaxRetryDelay { get; set; }
```

<a id="measuringinterval"></a>

## MeasuringInterval

- Name: `MeasuringInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How often an instance counts what is in the outbox while something listens to its metrics, 15 seconds by default. A health check that is asked more often gets the same answer again. Without a listener or a health check nothing is counted.

```csharp
public TimeSpan MeasuringInterval { get; set; }
```

<a id="pollinginterval"></a>

## PollingInterval

- Name: `PollingInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How often the sending instance looks for new events when it has sent them all, a second by default.

```csharp
public TimeSpan PollingInterval { get; set; }
```

<a id="refusedretention"></a>

## RefusedRetention

- Name: `RefusedRetention`
- Modifiers: `nullable` `get; set`
- Returns: `TimeSpan?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How long an event that the broker refused stays in the outbox, 30 days by default. Until then [IRefusedEvents](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/irefusedevents.md) can send it again. Null keeps refused events until the application deletes them.

```csharp
public TimeSpan? RefusedRetention { get; set; }
```

<a id="reportage"></a>

## ReportAge

- Name: `ReportAge`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

How long after its publish an event that can't be sent is logged as an error, even before it has failed [OutboxOptions.ReportAttempts](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#reportattempts) times. An hour by default. It counts from the publish for a refused event that is sent again too.

```csharp
public TimeSpan ReportAge { get; set; }
```

<a id="reportattempts"></a>

## ReportAttempts

- Name: `ReportAttempts`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

After how many failed attempts to send it an event is logged as an error, 20 by default, which takes about eight minutes when the broker can't be reached. It is logged once and stays in the outbox, and is tried again as before.

```csharp
public int ReportAttempts { get; set; }
```

<a id="sendinbackground"></a>

## SendInBackground

- Name: `SendInBackground`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers/OutboxOptions.cs)

Whether a background service of this application sends the outboxes, as it does by default. Without it they are only sent when something else calls [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ioutboxsender/methods.md#sendallasync-cancellationtoken), such as the timer of an Azure Functions application, or by another application on the same database. An Azure Functions application with LaunchPad's timer for the outbox has no such service, whatever this says.

```csharp
public bool SendInBackground { get; set; }
```
