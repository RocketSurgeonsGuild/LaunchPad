# IIdempotencyScope Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation.md)
- Type: [IIdempotencyScope](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md)
- Kind: `Methods`
- Members: `1`

Names the caller an idempotency key belongs to, so two callers who send the same key don't see each other's responses. The idempotency behavior stores a response under the operation, this scope and the key. Rocket.Surgery.LaunchPad.AspNetCore registers one that names the authenticated user, and Rocket.Surgery.LaunchPad.Authorization one that names the caller it checked, which comes before it; an application registers its own to scope keys otherwise (a tenant, an API client), and it replaces either.

<a id="getcaller"></a>

## GetCaller

- Name: `GetCaller`
- Modifiers: `abstract`
- Returns: [IdempotencyCaller](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation/idempotencycaller.md)

The caller of the request being handled: [IdempotencyCaller.Named(string?)](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation/idempotencycaller/methods.md#named-string), [IdempotencyCaller.Anonymous](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#anonymous) where there is none, or [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown) where there is one that can't be told from others, whose request then fails.

```csharp
public interface IIdempotencyScope
{
    public abstract IdempotencyCaller GetCaller()
    {
        // ...
    }
}
```

## Returns

[IdempotencyCaller](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.foundation/idempotencycaller.md) -- The caller.
