# UserIdempotencyScope Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3697/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3697/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Methods`
- Members: `1`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the ID of the authenticated user of the current request, its `ClaimTypes.NameIdentifier` claim or else its `sub` claim. An anonymous request, or one with no such claim, has no scope, and its key belongs to the operation alone.

<a id="getscope"></a>

## GetScope

- Name: `GetScope`
- Modifiers: `nullable`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3697-merge.Sha.59d1cf11fa265f261138de0f481b935b26461af0/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L20-L22)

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
