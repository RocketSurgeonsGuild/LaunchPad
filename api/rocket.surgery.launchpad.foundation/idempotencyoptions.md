# IdempotencyOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.741`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/foundation/src/Foundation/Idempotency/IdempotencyOptions.cs)

How long the idempotency behavior keeps a key. Change it with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`; a value that makes no sense stops the application when it starts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class IdempotencyOptions
{
    // ...
}
```

## Constructors

- [IdempotencyOptions](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptions/constructors.md#constructor)

## Properties

- [Expiration](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) : `TimeSpan` `get; set` -- How long a stored response is kept: 24 hours unless the application says otherwise.
- [InUseExpiration](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration) : `TimeSpan` `get; set` -- How long a key is in use when nobody answers its request, because the process was killed for example: 5 minutes unless the application says otherwise. The same request sent again meanwhile is answered with [Conflict](/LaunchPad/api/rocket.surgery.launchpad.foundation/conflict.md), and runs after it. Make it longer than any handler takes: it isn't renewed, so a handler that is still running when it ends can run a second time beside itself.
