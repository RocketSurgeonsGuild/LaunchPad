# UserIdempotencyScope Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Constructors`
- Members: `1`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

<a id="constructor"></a>
<a id="constructor-ihttpcontextaccessor"></a>

## UserIdempotencyScope(IHttpContextAccessor)

- Name: `Constructor(IHttpContextAccessor)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L16)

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
