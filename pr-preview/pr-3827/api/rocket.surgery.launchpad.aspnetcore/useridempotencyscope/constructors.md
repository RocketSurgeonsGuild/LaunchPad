# UserIdempotencyScope Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Constructors`
- Members: `1`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the user of the current request, by the issuer and the value of the `ClaimTypes.NameIdentifier` claim or else the `sub` claim. A user who is signed in without one is `IdempotencyCaller.Unknown`, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope doesn't know, so there the caller is `IdempotencyCaller.Unknown` too.

<a id="constructor"></a>
<a id="constructor-ihttpcontextaccessor"></a>

## UserIdempotencyScope(IHttpContextAccessor)

- Name: `Constructor(IHttpContextAccessor)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L20)

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the user of the current request, by the issuer and the value of the `ClaimTypes.NameIdentifier` claim or else the `sub` claim. A user who is signed in without one is `IdempotencyCaller.Unknown`, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope doesn't know, so there the caller is `IdempotencyCaller.Unknown` too.

```csharp
public sealed class UserIdempotencyScope
{
    public UserIdempotencyScope(
        IHttpContextAccessor accessor)
    {
        // ...
    }
}
```

## Parameters

- `accessor` (`IHttpContextAccessor`)
  The accessor of the current request.

## Remarks

Only identities that are authenticated count, and each of them needs an ID: one without may be what tells two users apart.
