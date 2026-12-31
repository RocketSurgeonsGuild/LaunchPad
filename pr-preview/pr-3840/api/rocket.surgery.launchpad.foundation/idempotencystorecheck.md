# IdempotencyStoreCheck

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/foundation/src/Foundation/Idempotency/IdempotencyStoreCheck.cs)

Says in the log, when the application starts, that it has requests with an idempotency key and no [IIdempotencyStore](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/iidempotencystore.md), so that a request sent again runs again. LaunchPad registers it in each Keryx host.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class IdempotencyStoreCheck
{
    // ...
}
```

## Methods

- [Register(IServiceCollection)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/idempotencystorecheck/methods.md#register-iservicecollection) : `IServiceCollection` `static` -- Has the application check it when it starts.
