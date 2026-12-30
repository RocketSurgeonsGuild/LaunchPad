# UserIdempotencyScope Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Methods`
- Members: `1`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

<a id="getscope"></a>

## GetScope

- Name: `GetScope`
- Modifiers: `nullable`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L20-L22)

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
