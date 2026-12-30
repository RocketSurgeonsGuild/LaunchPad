# IdempotencyOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptions](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md)
- Kind: `Properties`
- Members: `2`

How long the idempotency behavior keeps a key. Change it with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`; a value that makes no sense stops the application when it starts.

<a id="expiration"></a>

## Expiration

- Name: `Expiration`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/foundation/src/Foundation/Idempotency/IdempotencyOptions.cs)

How long a stored response is kept: 24 hours unless the application says otherwise.

```csharp
public TimeSpan Expiration { get; set; }
```

<a id="inuseexpiration"></a>

## InUseExpiration

- Name: `InUseExpiration`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/foundation/src/Foundation/Idempotency/IdempotencyOptions.cs)

How long a key is in use when nobody answers its request, because the process was killed for example: 5 minutes unless the application says otherwise. The same request sent again meanwhile is answered with [Conflict](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.foundation/conflict.md), and runs after it. Make it longer than any handler takes: it isn't renewed, so a handler that is still running when it ends can run a second time beside itself.

```csharp
public TimeSpan InUseExpiration { get; set; }
```
