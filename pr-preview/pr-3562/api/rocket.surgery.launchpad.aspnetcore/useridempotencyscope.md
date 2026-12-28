# UserIdempotencyScope

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1453`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3562-merge.Sha.71a03d28916172028d428bb2a1a46f3cd368672d/src/AspNetCore/Idempotency/UserIdempotencyScope.cs)
- Implements: `IIdempotencyScope`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore;

public sealed class UserIdempotencyScope
    : Rocket.Surgery.LaunchPad.Foundation.IIdempotencyScope
{
    // ...
}
```

## Constructors

- [UserIdempotencyScope(IHttpContextAccessor)](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope/constructors.md#constructor-ihttpcontextaccessor) -- The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

## Methods

- [GetScope](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope/methods.md#getscope) : `string?` -- The caller of the request being handled, or null when there is none (an anonymous request).
