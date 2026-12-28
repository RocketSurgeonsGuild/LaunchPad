# IdempotencyOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1438`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3539-merge.Sha.9aa858b4ff85d6c86ebbe6371a9adac3d47bd4b1/src/Foundation/Idempotency/IdempotencyOptions.cs)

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

- [IdempotencyOptions](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation/idempotencyoptions/constructors.md#constructor)

## Properties

- [Expiration](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) : `TimeSpan` `get; set` -- How long a stored response is kept: 24 hours unless the application says otherwise.
