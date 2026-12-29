# IdempotencyOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1471`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3589-merge.Sha.e1967ed9dbd5f9b52c8e6cfffe99b2cd4b67b867/src/Foundation/Idempotency/IdempotencyOptions.cs)

How the idempotency behavior keeps the responses it stores. Change them with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class IdempotencyOptions
{
    // ...
}
```

## Constructors

- [IdempotencyOptions](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.foundation/idempotencyoptions/constructors.md#constructor)

## Properties

- [Expiration](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) : `TimeSpan` `get; set` -- How long a stored response is kept: 24 hours unless the application says otherwise.
