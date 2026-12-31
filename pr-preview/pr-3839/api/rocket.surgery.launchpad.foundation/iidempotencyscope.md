# IIdempotencyScope

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/foundation/src/Foundation/IIdempotencyScope.cs)

Names the caller an idempotency key belongs to, so two callers who send the same key don't see each other's responses. The idempotency behavior stores a response under the operation, this scope and the key. Rocket.Surgery.LaunchPad.AspNetCore registers one that names the authenticated user, and Rocket.Surgery.LaunchPad.Authorization one that names the caller it checked, which comes before it; an application registers its own to scope keys otherwise (a tenant, an API client), and it replaces either.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IIdempotencyScope
{
    // ...
}
```

## Remarks

Without a scope registered, or when it says that there is no caller, a key belongs to its operation alone.

## Methods

- [GetCaller](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/iidempotencyscope/methods.md#getcaller) : [IdempotencyCaller](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/idempotencycaller.md) `abstract` -- The caller of the request being handled: [IdempotencyCaller.Named(string?)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#named-string), [IdempotencyCaller.Anonymous](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#anonymous) where there is none, or [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown) where there is one that can't be told from others, whose request then fails.
