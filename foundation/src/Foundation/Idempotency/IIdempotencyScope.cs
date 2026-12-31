namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Names the caller an idempotency key belongs to, so two callers who send the same key don't see each other's responses. The idempotency
///     behavior stores a response under the operation, this scope and the key. Rocket.Surgery.LaunchPad.AspNetCore registers one that names the
///     authenticated user, and Rocket.Surgery.LaunchPad.Authorization one that names the caller it checked, which comes before it; an application
///     registers its own to scope keys otherwise (a tenant, an API client), and it replaces either.
/// </summary>
/// <remarks>Without a scope registered, or when it says that there is no caller, a key belongs to its operation alone.</remarks>
[PublicAPI]
public interface IIdempotencyScope
{
    /// <summary>
    ///     The caller of the request being handled: <see cref="IdempotencyCaller.Named" />, <see cref="IdempotencyCaller.Anonymous" /> where there is
    ///     none, or <see cref="IdempotencyCaller.Unknown" /> where there is one that can't be told from others, whose request then fails.
    /// </summary>
    /// <returns>The caller.</returns>
    IdempotencyCaller GetCaller();
}
