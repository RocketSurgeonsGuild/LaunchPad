# IIdempotencyScope

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1452`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/Foundation/IIdempotencyScope.cs)

Names the caller an idempotency key belongs to, so two callers who send the same key don't see each other's responses. The idempotency behavior stores a response under the operation, this scope and the key. Rocket.Surgery.LaunchPad.AspNetCore registers one that names the authenticated user; an application registers its own to scope keys otherwise (a tenant, an API client), and it replaces the default.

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

- [GetScope](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation/iidempotencyscope/methods.md#getscope) : `string?` `abstract` -- The caller of the request being handled, or null when there is none (an anonymous request).
