# IIdempotencyScope Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation.md)
- Type: [IIdempotencyScope](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md)
- Kind: `Methods`
- Members: `1`

Names the caller an idempotency key belongs to, so two callers who send the same key don't see each other's responses. The idempotency behavior stores a response under the operation, this scope and the key. Rocket.Surgery.LaunchPad.AspNetCore registers one that names the authenticated user, and Rocket.Surgery.LaunchPad.Authorization one that names the caller it checked, which comes before it; an application registers its own to scope keys otherwise (a tenant, an API client), and it replaces either.

<a id="getscope"></a>

## GetScope

- Name: `GetScope`
- Modifiers: `abstract` `nullable`
- Returns: `string?`

The caller of the request being handled, or null when there is none (an anonymous request).

```csharp
public interface IIdempotencyScope
{
    public abstract string? GetScope()
    {
        // ...
    }
}
```

## Returns

`string?` -- The caller.
