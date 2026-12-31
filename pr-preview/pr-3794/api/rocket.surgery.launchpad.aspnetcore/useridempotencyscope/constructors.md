# UserIdempotencyScope Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Constructors`
- Members: `1`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

<a id="constructor"></a>
<a id="constructor-ihttpcontextaccessor"></a>

## UserIdempotencyScope(IHttpContextAccessor)

- Name: `Constructor(IHttpContextAccessor)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L16)

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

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
