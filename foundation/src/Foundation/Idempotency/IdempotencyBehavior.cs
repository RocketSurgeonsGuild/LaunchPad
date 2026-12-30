using System.ComponentModel;
using System.Text.Json;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     What LaunchPad's idempotency behavior does with a request that has a key (docs/adr/0016-idempotency-is-a-mediator-behavior.md). The
///     behavior itself is written into each Keryx host, as this package doesn't depend on Keryx, and only calls this.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class IdempotencyBehavior
{
    /// <summary>
    ///     Answers a request whose key was seen before with the response stored for it, and runs the handler of any other and stores what it
    ///     answers. A handler that throws or refuses the caller stores nothing and releases the key.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="key">The key its caller sent.</param>
    /// <param name="next">Runs the rest of the pipeline.</param>
    /// <param name="idempotent">What reads and writes the request's responses.</param>
    /// <param name="store">Where the entries are.</param>
    /// <param name="json">The application's JSON options.</param>
    /// <param name="options">How long an entry is kept: the defaults of <see cref="IdempotencyOptions" /> when null.</param>
    /// <param name="scope">Names the caller the key belongs to, if anything does.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="TRequest">The request.</typeparam>
    /// <typeparam name="TResponse">Its response.</typeparam>
    /// <returns>The response.</returns>
    /// <remarks>
    ///     Two misuses of a key are answered through the response's cases, as the IETF draft for the <c>Idempotency-Key</c> header says, and the
    ///     handler does not run: a key sent again with a request whose JSON, without the key, differs from the first is answered with
    ///     <see cref="UnprocessableEntity" /> (422), and a key whose first request is still running with <see cref="Conflict" /> (409).
    /// </remarks>
    public static async ValueTask<TResponse> HandleAsync<TRequest, TResponse>(
        TRequest request,
        string key,
        Func<CancellationToken, ValueTask<TResponse>> next,
        IIdempotentRequest<TRequest, TResponse> idempotent,
        IIdempotencyStore store,
        JsonSerializerOptions json,
        IdempotencyOptions? options,
        IIdempotencyScope? scope,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(idempotent);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(json);

        var expiration = ( options ?? new() ).Expiration;
        var hash = idempotent.Hash(request, json);
        var storeKey = StoreKey(idempotent.Operation, scope?.GetScope(), key);
        var running = IdempotencyEntry.Running(hash);
        if (await store.GetAsync(storeKey, cancellationToken).ConfigureAwait(false) is { } entry)
        {
            if (Answer(idempotent, json, entry, hash, out var answer)) return answer;

            // An entry this behavior can't read (one written before, or of a case the response no longer has) is replaced.
            await store.SetAsync(storeKey, running, expiration, cancellationToken).ConfigureAwait(false);
        }
        else if (!await store.TryAddAsync(storeKey, running, expiration, cancellationToken).ConfigureAwait(false))
        {
            // Another request with the key began in between: it is still running, or was answered just now.
            return await store.GetAsync(storeKey, cancellationToken).ConfigureAwait(false) is { } added && Answer(idempotent, json, added, hash, out var answer)
                ? answer
                : idempotent.KeyInUse(KeyInUse());
        }

        TResponse response;
        try
        {
            response = await next(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // A handler that throws stores nothing, and releases the key, so a retry runs.
            await store.RemoveAsync(storeKey, CancellationToken.None).ConfigureAwait(false);
            throw;
        }

        // The work is done: the answer is stored, or the key released, even when the caller went away meanwhile (its token cancelled), or the
        // entry would stay running and every retry with the key would be answered Conflict until it expires.
        if (idempotent.Write(response, json) is { } written)
            await store.SetAsync(storeKey, IdempotencyEntry.Answered(hash, written), expiration, CancellationToken.None).ConfigureAwait(false);
        else
            await store.RemoveAsync(storeKey, CancellationToken.None).ConfigureAwait(false);

        return response;
    }

    // "{operation}:{key}" for a request with no caller, "{operation}@{caller}:{key}" for one with a caller. The caller is escaped, so the first
    // ':' after the '@' ends it and no caller and key can make the key of another.
    private static string StoreKey(string operation, string? caller, string key) =>
        string.IsNullOrEmpty(caller)
            ? string.Concat(operation, ":", key)
            : string.Concat(operation, "@", Uri.EscapeDataString(caller), ":", key);

    // What a key that has an entry is answered with: false when the entry can't be read, and the request runs.
    private static bool Answer<TRequest, TResponse>(
        IIdempotentRequest<TRequest, TResponse> idempotent,
        JsonSerializerOptions json,
        ReadOnlyMemory<byte> entry,
        string hash,
        [MaybeNullWhen(false)] out TResponse answer
    )
    {
        var opened = IdempotencyEntry.Open(entry);
        if (opened.Hash is null)
        {
            answer = default;
            return false;
        }

        if (!string.Equals(opened.Hash, hash, StringComparison.Ordinal))
        {
            answer = idempotent.KeyReused(new("The idempotency key was sent before with a different request."));
            return true;
        }

        if (opened.Response is not { } response)
        {
            answer = idempotent.KeyInUse(KeyInUse());
            return true;
        }

        return idempotent.TryRead(response, json, out answer);
    }

    private static Conflict KeyInUse() => new("The request first sent with this idempotency key is still running; send it again once it is answered.");
}
