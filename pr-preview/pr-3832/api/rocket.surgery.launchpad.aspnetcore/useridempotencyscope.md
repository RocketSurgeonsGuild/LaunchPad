# UserIdempotencyScope

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1572`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3832-merge.Sha.4a22a25bc9681faa9dfdd1a0726ff65176030c8d/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs)
- Implements: `IIdempotencyScope`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the user of the current request, by the issuer and the value of the `ClaimTypes.NameIdentifier` claim or else the `sub` claim. A user who is signed in without one is `IdempotencyCaller.Unknown`, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope doesn't know, so there the caller is `IdempotencyCaller.Unknown` too.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore;

public sealed class UserIdempotencyScope
    : Rocket.Surgery.LaunchPad.Foundation.IIdempotencyScope
{
    // ...
}
```

## Remarks

Only identities that are authenticated count, and each of them needs an ID: one without may be what tells two users apart.

## Constructors

- [UserIdempotencyScope(IHttpContextAccessor)](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope/constructors.md#constructor-ihttpcontextaccessor) -- The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the user of the current request, by the issuer and the value of the `ClaimTypes.NameIdentifier` claim or else the `sub` claim. A user who is signed in without one is `IdempotencyCaller.Unknown`, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope doesn't know, so there the caller is `IdempotencyCaller.Unknown` too.

## Methods

- [CallerOf(ClaimsPrincipal)](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope/methods.md#callerof-claimsprincipal) : `IdempotencyCaller` `static` -- Names a user as this scope does, for a scope of the application's own that knows the user from somewhere else, such as the connection of a SignalR hub.
- [GetCaller](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope/methods.md#getcaller) : `IdempotencyCaller` -- The caller of the request being handled: `IdempotencyCaller.Named`, `IdempotencyCaller.Anonymous` where there is none, or `IdempotencyCaller.Unknown` where there is one that can't be told from others, whose request then fails.
