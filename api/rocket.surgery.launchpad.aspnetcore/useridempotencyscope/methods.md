# UserIdempotencyScope Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Methods`
- Members: `1`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

<a id="getscope"></a>

## GetScope

- Name: `GetScope`
- Modifiers: `nullable`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L20-L22)

The caller of the request being handled, or null when there is none (an anonymous request).

```csharp
public sealed class UserIdempotencyScope
{
    public string? GetScope()
    {
        // ...
    }
}
```

## Returns

`string?` -- The caller.
