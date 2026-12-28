# OutboxOptions Properties

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [OutboxOptions](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions.md)
- Kind: `Properties`
- Members: `4`

How the outbox is sent.

<a id="batchsize"></a>

## BatchSize

- Name: `BatchSize`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxOptions.cs)

How many events are read from the outbox at a time, 100 by default.

```csharp
public int BatchSize { get; set; }
```

<a id="leaseduration"></a>

## LeaseDuration

- Name: `LeaseDuration`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxOptions.cs)

How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for that. It has to be longer than a transport may take for one send ( `IEventSender.MaxSendDuration`).

```csharp
public TimeSpan LeaseDuration { get; set; }
```

<a id="maxretrydelay"></a>

## MaxRetryDelay

- Name: `MaxRetryDelay`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxOptions.cs)

The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts with a second and doubles the wait each time. Nothing is ever given up because of it.

```csharp
public TimeSpan MaxRetryDelay { get; set; }
```

<a id="pollinginterval"></a>

## PollingInterval

- Name: `PollingInterval`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxOptions.cs)

How often the sending instance looks for new events when it has sent them all, a second by default.

```csharp
public TimeSpan PollingInterval { get; set; }
```
