# IIdempotencyScope

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1750`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Foundation/IIdempotencyScope.cs)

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

Without a scope registered, or when it names no caller, a key belongs to its operation alone.

## Methods

- [GetScope](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/iidempotencyscope/methods.md#getscope) : `string?` `abstract` -- The caller of the request being handled, or null when there is none (an anonymous request).
